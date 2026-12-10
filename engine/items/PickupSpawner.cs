using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

// Spawns the data-defined pickups of the room the player is in (pickups.json),
// skipping any whose flag is already set.
public partial class PickupSpawner : Node
{
	private const string DataPath = "res://maps/data/pickups.json";

	[Export] public ScreenScroller Scroller { get; set; }

	private record PickupDef(ItemId Item, Vector2I Tile);
	private record Live(Pickup Node, Vector2I Room);

	private readonly Dictionary<string, List<PickupDef>> _table = new();
	private readonly List<Live> _live = new();
	private PackedScene _scene;
	private string _mapId = "";
	private Vector2I _roomSize = new(160, 128);

	public override void _Ready()
	{
		_scene = GD.Load<PackedScene>("res://engine/items/pickup.tscn");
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

	// Both signals can arrive mid-physics-step, and adding an Area2D then is an error,
	// so (like WarpManager) wait until the end of the frame.
	private void OnScrollStarted(Vector2I next) =>
		Callable.From(() => Spawn(next)).CallDeferred();

	private void OnRoomChanged(Vector2I room) =>
		Callable.From(() => { Prune(room); Spawn(room); }).CallDeferred();

	private void Spawn(Vector2I room)
	{
		if (_live.Exists(l => l.Room == room)) return; // already spawned at ScrollStarted
		if (!_table.TryGetValue($"{_mapId}:{room.X:X}{room.Y:X}", out var defs)) return;

		Vector2 origin = new(room.X * _roomSize.X, room.Y * _roomSize.Y);
		for (int i = 0; i < defs.Count; i++)
		{
			if (defs[i] == null) continue; // bad entry; kept in the list so indexes stay stable

			string flag = FlagKeys.Pickup(_mapId, room.X, room.Y, i);
			if (GameState.Instance.Has(flag)) continue;

			Pickup pickup = _scene.Instantiate<Pickup>();
			pickup.Item = defs[i].Item;
			pickup.OnceFlag = flag;
			pickup.Position = origin + new Vector2(defs[i].Tile.X * 16 + 8, defs[i].Tile.Y * 16 + 8);
			AddChild(pickup);
			_live.Add(new Live(pickup, room));
		}
	}

	// Frees every spawned pickup that isn't in `keep` (null = free them all).
	private void Prune(Vector2I? keep)
	{
		for (int i = _live.Count - 1; i >= 0; i--)
		{
			if (keep == _live[i].Room) continue;
			if (IsInstanceValid(_live[i].Node)) _live[i].Node.QueueFree();
			_live.RemoveAt(i);
		}
	}

	private void LoadTable()
	{
		string text = Godot.FileAccess.GetFileAsString(DataPath);
		if (string.IsNullOrEmpty(text)) { GD.PushError($"PickupSpawner: could not read {DataPath}"); return; }

		using JsonDocument doc = JsonDocument.Parse(text);
		foreach (JsonProperty room in doc.RootElement.EnumerateObject())
		{
			var list = new List<PickupDef>();
			foreach (JsonElement e in room.Value.EnumerateArray())
			{
				string kind = e.TryGetProperty("kind", out JsonElement k) ? k.GetString() : "visible";
				if (kind != "visible") { list.Add(null); continue; }
				string name = e.GetProperty("item").GetString();
				if (!Enum.TryParse(name, out ItemId id))
				{
					GD.PushWarning($"PickupSpawner: '{name}' (in {room.Name}) is not an ItemId.");
					list.Add(null);
					continue;
				}
				JsonElement t = e.GetProperty("tile");
				list.Add(new PickupDef(id, new Vector2I(t[0].GetInt32(), t[1].GetInt32())));
			}
			_table[room.Name] = list;
		}
	}
}
