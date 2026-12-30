using System.Collections.Generic;
using System.Text.Json;
using Godot;

public enum EventTrigger { None, KillAll, Button, PushBlock }
public enum EventEffect { None, OpenShutters, RevealChest, RevealStairs, DropKey, ClearMidboss }

public sealed class RoomEvent
{
	public EventTrigger Trigger;
	public EventEffect Effect;
	public readonly List<Vector2I> Cells = new();
	public int Cover = -1;
	public Vector2I Button;
	public Vector2I Block;
	public int Floor = -1;
	public string Hint = "";
}

public partial class RoomEvents : Node
{
	private const int CellSize = 16;
	private const int PushTicksNeeded = 16;
	private const int ButtonTicksNeeded = 24;

	public static RoomEvents Instance { get; private set; }

	[Export] public ScreenScroller Scroller { get; set; }
	[Export] public EntitySpawner Spawner { get; set; }
	[Export] public PackedScene PickupScene { get; set; }
	[Export] public AudioStream SecretSound { get; set; }
	[Export] public AudioStream SwitchSound { get; set; }

	private readonly Dictionary<Vector2I, RoomEvent> _events = new();
	private string _mapId = "";
	private Vector2I _cellsPerRoom = new(10, 8);
	private int _pushTicks;
	private bool _sliding;
	private Node2D _droppedKey;
	private int _buttonTicks;

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		if (Spawner != null)
			Spawner.RoomCleared += OnRoomCleared;
		if (Scroller != null)
			Scroller.RoomChanged += OnRoomChanged;
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(Spawner))
			Spawner.RoomCleared -= OnRoomCleared;
		if (IsInstanceValid(Scroller))
			Scroller.RoomChanged -= OnRoomChanged;
	}

	public void SetMap(MapInfo map)
	{
		_events.Clear();
		_mapId = map.MapId;
		_cellsPerRoom = new Vector2I(map.RoomSize.X / CellSize, map.RoomSize.Y / CellSize);
		if (string.IsNullOrEmpty(map.EventTable))
			return;

		using JsonDocument doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(map.EventTable));
		foreach (JsonProperty entry in doc.RootElement.EnumerateObject())
		{
			Vector2I room = new(System.Convert.ToInt32(entry.Name.Substring(0, 1), 16),
				System.Convert.ToInt32(entry.Name.Substring(1, 1), 16));
			JsonElement e = entry.Value;
			RoomEvent ev = new()
			{
				Trigger = System.Enum.Parse<EventTrigger>(e.GetProperty("trigger").GetString()),
				Effect = System.Enum.Parse<EventEffect>(e.GetProperty("effect").GetString()),
				Cover = e.TryGetProperty("cover", out JsonElement c) ? c.GetInt32() : -1,
				Floor = e.TryGetProperty("floor", out JsonElement f) ? f.GetInt32() : -1,
				Button = Vec(e, "button"),
				Block = Vec(e, "block"),
				Hint = e.TryGetProperty("hint", out JsonElement h) ? h.GetString() : "",
			};
			if (e.TryGetProperty("cells", out JsonElement cells))
				foreach (JsonElement cell in cells.EnumerateArray())
					ev.Cells.Add(new Vector2I(cell[0].GetInt32(), cell[1].GetInt32()));
			_events[room] = ev;

			bool hides = ev.Effect is EventEffect.RevealChest or EventEffect.RevealStairs;
			if (hides && ev.Cover >= 0 && !IsSolved(room))
				foreach (Vector2I local in ev.Cells)
					InteractiveTiles.Instance?.Cover(room * _cellsPerRoom + local, ev.Cover);
		}
	}

	private static Vector2I Vec(JsonElement e, string key) =>
		e.TryGetProperty(key, out JsonElement v) ? new Vector2I(v[0].GetInt32(), v[1].GetInt32()) : Vector2I.Zero;

	public string FlagFor(Vector2I room) => $"{_mapId}:event:{room.X:X}{room.Y:X}";
	public bool IsSolved(Vector2I room) => GameState.Instance?.Has(FlagFor(room)) ?? false;
	public string HintFor(Vector2I room) => _events.TryGetValue(room, out RoomEvent ev) ? ev.Hint : "";

	public bool ShouldCloseShutters(Vector2I room) =>
		_events.TryGetValue(room, out RoomEvent ev)
		&& ev.Effect is (EventEffect.OpenShutters or EventEffect.ClearMidboss)
		&& !IsSolved(room);

	private void OnRoomChanged(Vector2I room)
	{
		_pushTicks = 0;
		_buttonTicks = 0;
		if (IsInstanceValid(_droppedKey))
			_droppedKey.QueueFree();
		_droppedKey = null;

		if (_events.TryGetValue(room, out RoomEvent ev) && ev.Effect == EventEffect.DropKey && IsSolved(room))
			Callable.From(() => DropKey(room, ev)).CallDeferred();
	}

	private void OnRoomCleared(Vector2I room)
	{
		if (_events.TryGetValue(room, out RoomEvent ev) && ev.Trigger == EventTrigger.KillAll)
			Solve(room, ev);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Scroller == null || !_events.TryGetValue(Scroller.CurrentRoom, out RoomEvent ev))
			return;
		Vector2I room = Scroller.CurrentRoom;
		if (IsSolved(room) || GetTree().GetFirstNodeInGroup("player") is not Player player)
			return;

		if (ev.Trigger == EventTrigger.Button)
		{
			Vector2 feet = player.GlobalPosition + new Vector2(0, 4);
			bool onButton = CellAt(feet) == room * _cellsPerRoom + ev.Button && !player.InAir;
			_buttonTicks = onButton ? _buttonTicks + 1 : 0;
			if (_buttonTicks < ButtonTicksNeeded)
				return;
			_buttonTicks = 0;
			InteractiveTiles.Instance?.TryInteract(feet, Interaction.Press);
			Sfx.Play(SwitchSound);
			Solve(room, ev);
		}
		else if (ev.Trigger == EventTrigger.PushBlock && !_sliding)
		{
			Vector2I block = room * _cellsPerRoom + ev.Block;
			_pushTicks = player.IsPushing && CellAt(player.FrontProbe) == block ? _pushTicks + 1 : 0;
			if (_pushTicks < PushTicksNeeded)
				return;

			_pushTicks = 0;
			_sliding = InteractiveTiles.Instance?.TrySlideTile(block, player.Facing, ev.Floor, () =>
			{
				_sliding = false;
				Solve(room, ev);
			}) ?? false;
		}
	}

	private static Vector2I CellAt(Vector2 p) =>
		new(Mathf.FloorToInt(p.X / CellSize), Mathf.FloorToInt(p.Y / CellSize));

	private void Solve(Vector2I room, RoomEvent ev)
	{
		if (IsSolved(room))
			return;
		GameState.Instance?.Set(FlagFor(room));

		InteractiveTiles tiles = InteractiveTiles.Instance;
		switch (ev.Effect)
		{
			case EventEffect.OpenShutters:
				tiles?.InteractAll(Interaction.Clear, tiles.DoorSound);
				break;

			case EventEffect.RevealChest:
			case EventEffect.RevealStairs:
				foreach (Vector2I local in ev.Cells)
					tiles?.Uncover(room * _cellsPerRoom + local);
				Sfx.Play(SecretSound);
				WarpManager.Instance?.Refresh();
				break;

			case EventEffect.DropKey:
				DropKey(room, ev);
				Sfx.Play(SecretSound);
				break;

			case EventEffect.ClearMidboss:
				tiles?.InteractAll(Interaction.Clear, tiles.DoorSound);
				WarpManager.Instance?.Refresh();
				break;
		}
	}

	private void DropKey(Vector2I room, RoomEvent ev)
	{
		if (PickupScene == null || ev.Cells.Count == 0 || Spawner == null)
			return;

		Pickup key = PickupScene.Instantiate<Pickup>();
		key.Item = ItemId.SmallKey;
		key.OnceFlag = FlagFor(room) + ":key";
		Vector2I cell = room * _cellsPerRoom + ev.Cells[0];
		key.Position = new Vector2(cell.X * CellSize + CellSize / 2, cell.Y * CellSize + CellSize / 2);
		Spawner.GetParent().AddChild(key);
		_droppedKey = key;
	}
}
