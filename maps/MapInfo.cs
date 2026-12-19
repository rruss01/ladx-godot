using Godot;
using System.Text.Json;

// Root node of every map scene
public partial class MapInfo : Node2D
{
	// Unique name
	[Export] public string MapId { get; set; } = "";

	[Export] public Vector2I MinRoom { get; set; } = Vector2I.Zero;
	[Export] public Vector2I MaxRoom { get; set; } = Vector2I.Zero;
	[Export] public Vector2I RoomSize { get; set; } = new Vector2I(160, 128);
	[Export] public int DungeonId { get; set; } = -1;

	[ExportGroup("Tile Data")]
	[Export] public Texture2D CollisionMask { get; set; }
	[Export] public Texture2D TileIds { get; set; }
	[Export(PropertyHint.File, "*.json")] public string TileLabels { get; set; } = "";
	[Export(PropertyHint.File, "*.json")] public string AnimatedTilesTable { get; set; } = "";
	[Export(PropertyHint.File, "*.json")] public string TerrainTable { get; set; } = "";
	[Export] public TileMapLayer Animated { get; set; }
	[Export] public TileMapLayer Objects { get; set; } 

	[ExportGroup("Music")]
	// Set to give each room its own song (any map, not just the overworld). Leave empty
	// to play 'Music' everywhere on this map.
	[Export] public MusicRegions MusicRegions { get; set; }
	[Export] public MusicTrack Music { get; set; } = MusicTrack.None;

	// Every doorway, staircase and cave mouth in this map. WarpManager spawns the ones
	// for the current room only.
	[ExportGroup("Warps")]
	[Export(PropertyHint.File, "*.json")] public string WarpTable { get; set; } = "";
	[Export] public Godot.Collections.Array<WarpData> Warps { get; set; } = new();

	public override void _Ready()
	{
		LoadWarps();
		if (MapId == "")
			GD.PushWarning($"MapInfo on '{Name}' has no Map Id; permanent changes won't be kept apart.");
	}
	
	public void LoadWarps()
	{
		if (WarpTable == "") return;
		using JsonDocument doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(WarpTable));
		foreach (JsonElement w in doc.RootElement.EnumerateArray())
		{
			Warps.Add(new WarpData
			{
				Room = Vec(w, "room"),
				Area = new Rect2I(w.GetProperty("area")[0].GetInt32(), w.GetProperty("area")[1].GetInt32(),
								  w.GetProperty("area")[2].GetInt32(), w.GetProperty("area")[3].GetInt32()),
				DestinationMap = $"res://maps/{w.GetProperty("to").GetString()}.tscn",
				DestinationRoom = Vec(w, "toRoom"),
				DestinationScreenPosition = Vec(w, "toPos"),
			});
		}
	}
	
	private static Vector2I Vec(JsonElement w, string key) =>
		w.TryGetProperty(key, out JsonElement v) ? new Vector2I(v[0].GetInt32(), v[1].GetInt32()) : Vector2I.Zero;
}
