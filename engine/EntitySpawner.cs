using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Microsoft.VisualBasic;

public partial class EntitySpawner : Node2D
{
	[Signal] public delegate void RoomClearedEventHandler(Vector2I room);

	private const string DataPath = "res://maps/data/room_entities.json";
	private const int RecentRoomSlots = 6;   // wRecentRooms
	private const int RememberedPerRoom = 8; // one bit each in wEntitiesClearedRooms

	[Export] public ScreenScroller Scroller { get; set; }

	// Which scene to make for each entity name in the JSON (e.g. "Octorok" -> octorok.tscn).
	// Anything not listed here is skipped, so the file can name NPCs, owls and events long
	// before they exist. Fill this in the Inspector as you build each one.
	[Export] public Godot.Collections.Dictionary<string, PackedScene> Scenes { get; set; } = new();

	// Print every spawn and skip to the Output panel while testing.
	[Export] public bool DebugLog { get; set; }

	// One entry of a room's list. Its place in the list is the original's "load order".
	private record EntityDef(string Type, Vector2I Tile);
	private record Live(Node2D Node, Vector2I Room);

	private readonly Dictionary<string, List<EntityDef>> _table = new();
	private readonly List<Live> _live = new();
	private readonly Dictionary<Node, (string Key, int Index)> _slots = new();

	// wEntitiesClearedRooms: room key -> one bit per killed entity, by load order.
	private readonly Dictionary<string, int> _cleared = new();
	// wRecentRooms: the last 6 rooms entered. A room falling off the end forgets its kills.
	private readonly Queue<string> _recentRooms = new();

	private string _mapId = "";
	private Vector2I _roomSize = new(160, 128);
	private Vector2I? _announceCleared;

	public override void _Ready()
	{
		LoadTable();
		if (Scroller == null) return;
		Scroller.ScrollStarted += OnScrollStarted;
		Scroller.RoomChanged += OnRoomChanged;
	}

	public override void _ExitTree()
	{
		if (!IsInstanceValid(Scroller)) return;
		Scroller.ScrollStarted -= OnScrollStarted;
		Scroller.RoomChanged -= OnRoomChanged;
	}

	// Called by MapManager when a different map scene is loaded.
	public void SetMap(MapInfo map)
	{
		Prune(null);
		_mapId = map.MapId;
		_roomSize = map.RoomSize;
	}

	// Signals can arrive mid-physics-step, and adding bodies then is an error, so (like
	// PickupSpawner and WarpManager) wait until the end of the frame.
	private void OnScrollStarted(Vector2I next) =>
		Callable.From(() => Spawn(next)).CallDeferred();

	private void OnRoomChanged(Vector2I room) =>
		Callable.From(() => { Prune(room); Spawn(room); 
		OnEnteredRoom(room); }).CallDeferred();

	private void OnEnteredRoom(Vector2I room)
	{
		_announceCleared = null;
		MusicManager.Instance?.SetBossMusic(BossMusicIn(room));
		bool close = RoomEvents.Instance?.ShouldCloseShutters(room) ?? HasEnemiesLeft(room, null);
		if (close)
			InteractiveTiles.Instance?.CloseShuttersWhenClear();
		if (!HasEnemiesLeft(room, null))
			AnnounceCleared(room);
		if (HasEnemiesLeft(room, null))
			InteractiveTiles.Instance?.CloseShuttersWhenClear();
		else
			AnnounceCleared(room);
	}

	private string KeyFor(Vector2I room) => $"{_mapId}:{room.X:X}{room.Y:X}";

	private void Spawn(Vector2I room)
	{
		if (_live.Exists(l => l.Room == room)) return;   // already spawned at ScrollStarted

		string key = KeyFor(room);
		RememberVisit(key);
		if (!_table.TryGetValue(key, out List<EntityDef> defs)) return;

		int cleared = _cleared.GetValueOrDefault(key);
		Vector2 origin = new(room.X * _roomSize.X, room.Y * _roomSize.Y);

		for (int i = 0; i < defs.Count; i++)
		{
			EntityDef def = defs[i];
			if (i < RememberedPerRoom && (cleared & (1 << i)) != 0)
			{
				Log($"{key} #{i} {def.Type}: killed recently, stays dead");
				continue;
			}
			if (!Scenes.TryGetValue(def.Type, out PackedScene scene) || scene == null)
			{
				Log($"{key} #{i} {def.Type}: no scene yet, skipped");
				continue;
			}

			Node2D node = scene.Instantiate<Node2D>();
			if (node is Enemy beat && GameState.Instance != null && GameState.Instance.Has(beat.DefeatedFlag))
			{
				node.Free();
				continue;
			}
			// Tile (x, y) means the 16x16 cell, and our entities are centered on their origin.
			node.Position = origin + new Vector2(def.Tile.X * 16 + 8, def.Tile.Y * 16 + 8);

			// A lambda "captures" key and i, so each enemy remembers which bit is its own.
			int index = i;
			if (node is Enemy enemy)
				enemy.Killed += () => { MarkKilled(key, index); CheckRoomCleared(room, enemy); };
			_slots[node] = (key, index);

			AddChild(node);
			_live.Add(new Live(node, room));
			Log($"{key} #{i} {def.Type}: spawned at {node.Position}");
		}
	}

	private MusicTrack BossMusicIn(Vector2I room)
	{
		foreach (Live l in _live)
			if (l.Room == room && l.Node is Enemy e && IsInstanceValid(e) && !e.IsQueuedForDeletion()
				&& !e.IsDying && e.BossMusic != MusicTrack.None)
				return e.BossMusic;
		return MusicTrack.None;
	}	
	private void CheckRoomCleared(Vector2I room, Enemy justDied)
	{
		if (Scroller == null || Scroller.CurrentRoom != room)
			return;
		if (!HasEnemiesLeft(room, justDied))
			AnnounceCleared(room);
	}

	public void Adopt(Node2D child, Node2D parent)
	{
		int i = _live.FindIndex(l => l.Node == parent);
		Vector2I room = i >= 0 ? _live[i].Room
			: new Vector2I(Mathf.FloorToInt(child.Position.X / _roomSize.X), Mathf.FloorToInt(child.Position.Y / _roomSize.Y));

		if (_slots.TryGetValue(parent, out var slot))
		{
			_slots[child] = slot;
			if (child is Enemy enemy)
				enemy.Killed += () => { MarkKilled(slot.Key, slot.Index); CheckRoomCleared(room, enemy); };
		}

		CallDeferred(Node.MethodName.AddChild, child);
		_live.Add(new Live(child, room));
	}

	// may need to tweak sound effect?
	private void AnnounceCleared(Vector2I room)
	{
		if (_announceCleared == room) return;

		_announceCleared = room;
		if (RoomEvents.Instance == null)
		{
			InteractiveTiles iTiles = InteractiveTiles.Instance;
			iTiles?.InteractAll(Interaction.Clear, iTiles.DoorSound);
		}
		EmitSignal(SignalName.RoomCleared, room);
	}

	private bool HasEnemiesLeft(Vector2I room, Enemy ignore) =>
		_live.Exists(l => l.Room == room && l.Node is Enemy e && e != ignore
		&& IsInstanceValid(e) && !e.IsQueuedForDeletion() && !e.IsDying && e.CountsForRoomClear);

	private void MarkKilled(string key, int index)
	{
		if (index < RememberedPerRoom)
			_cleared[key] = _cleared.GetValueOrDefault(key) | (1 << index);
	}

	// UpdateRecentRoomsList (bank1.asm): add the room if it isn't already in the list; when
	// that pushes the oldest room out, its enemies come back next time.
	private void RememberVisit(string key)
	{
		if (_recentRooms.Contains(key)) return;
		_recentRooms.Enqueue(key);
		if (_recentRooms.Count > RecentRoomSlots)
			_cleared.Remove(_recentRooms.Dequeue());
	}

	// Frees every spawned entity that isn't in `keep` (null = free them all).
	private void Prune(Vector2I? keep)
	{
		for (int i = _live.Count - 1; i >= 0; i--)
		{
			if (keep == _live[i].Room) continue;
			if (IsInstanceValid(_live[i].Node)) _live[i].Node.QueueFree();
			_slots.Remove(_live[i].Node);
			_live.RemoveAt(i);
		}
	}

	private void LoadTable()
	{
		string text = Godot.FileAccess.GetFileAsString(DataPath);
		if (string.IsNullOrEmpty(text)) { GD.PushError($"EntitySpawner: could not read {DataPath}"); return; }

		using JsonDocument doc = JsonDocument.Parse(text);
		foreach (JsonProperty room in doc.RootElement.EnumerateObject())
		{
			var list = new List<EntityDef>();
			foreach (JsonElement e in room.Value.EnumerateArray())
			{
				JsonElement t = e.GetProperty("tile");
				list.Add(new EntityDef(e.GetProperty("type").GetString(),
					new Vector2I(t[0].GetInt32(), t[1].GetInt32())));
			}
			_table[room.Name] = list;
		}
	}

	private void Log(string message)
	{
		if (DebugLog)
			GD.Print("[EntitySpawner] " + message);
	}
}
