using System.Collections.Generic;
using System.Text.Json;
using Godot;

public enum TerrainType { Floor, TallGrass, ShallowWater, DeepWater, Pit, Ledge, TallGrassYellow,
	LedgeRight, LedgeLeft, LedgeUp, LedgeDown, Ladder }

public partial class TerrainMap : Node
{
	private const int CellSize = 16;

	public static TerrainMap Instance { get; private set; }

	[Export] public ScreenScroller Scroller { get; set; }

	private readonly Dictionary<int, TerrainType> _table = new();
	private MapInfo _map;
	private TileIdGrid _grid;

	public static Vector2I HopDirection(TerrainType t) => t switch
	{
		TerrainType.LedgeRight => Vector2I.Right,
		TerrainType.LedgeLeft  => Vector2I.Left,
		TerrainType.LedgeUp    => Vector2I.Up,
		TerrainType.LedgeDown  => Vector2I.Down,
		_ => Vector2I.Zero,
	};

	public override void _EnterTree() => Instance = this;

	// Called by MapManager each time a map loads, like InteractiveTiles.SetMap.
	public void SetMap(MapInfo map)
	{
		_table.Clear();
		_grid = null;
		_map = map;

		// No tile-id image or no table: this map is Floor everywhere.
		if (map.TileIds == null || string.IsNullOrEmpty(map.TerrainTable))
			return;

		using JsonDocument doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(map.TerrainTable));
		foreach (JsonProperty entry in doc.RootElement.EnumerateObject())
		{
			if (System.Enum.TryParse(entry.Value.GetString(), out TerrainType type))
				_table[int.Parse(entry.Name)] = type;
			else
				GD.PushWarning($"TerrainMap: unknown terrain \"{entry.Value.GetString()}\" for tile {entry.Name}.");
		}

		_grid = new TileIdGrid(map.TileIds);
	}

	// The terrain at a world point. Anything not in the table = Floor.
	public TerrainType At(Vector2 worldPoint)
	{
		if (_grid == null)
			return TerrainType.Floor;

		Vector2I cell = new(
			Mathf.FloorToInt(worldPoint.X / CellSize),
			Mathf.FloorToInt(worldPoint.Y / CellSize));

		// A reaction may have changed this cell
		int id;
		if (InteractiveTiles.Instance == null || !InteractiveTiles.Instance.TryGetReplacement(cell, out id))
		{
			Vector2I perRoom = new(Scroller.RoomSize.X / CellSize, Scroller.RoomSize.Y / CellSize);
			id = _grid.At(cell - Scroller.MinRoom * perRoom);
		}

		TerrainType type = _table.GetValueOrDefault(id, TerrainType.Floor);
		if (_map != null && _map.IsSideViewAt(worldPoint))
			return type == TerrainType.Ladder ? TerrainType.Ladder : TerrainType.Floor;
		return type;

	}
}
