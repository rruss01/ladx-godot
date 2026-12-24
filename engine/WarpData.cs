using Godot;

// One doorway, staircase or cave mouth, stored as plain data on a MapInfo.
// Nothing here is a node: WarpManager turns the warps of the CURRENT room into
// WarpTrigger nodes, and throws them away again when the screen changes.
[GlobalClass]
public partial class WarpData : Resource
{
	[Export] public string RequiredFlag { get; set; } = "";
	[Export] public bool Teleport { get; set; } = false;

	[ExportGroup("Source")]
	[Export] public Vector2I Room { get; set; } = Vector2I.Zero;

	// The trigger's rectangle, in pixels from the top-left of THAT room (0,0 - 160,128).
	[Export] public Rect2I Area { get; set; } = new Rect2I(0, 0, 16, 16);
	[Export] public bool OnFall { get; set; } = false;

	[ExportGroup("Destination")]
	[Export(PropertyHint.File, "*.tscn")] public string DestinationMap { get; set; } = "";
	[Export] public Vector2I DestinationRoom { get; set; } = Vector2I.Zero;
	[Export] public Vector2I DestinationScreenPosition { get; set; } = new Vector2I(80, 64);

	[ExportGroup("Sound")]
	[Export] public AudioStream Sound { get; set; }
	[Export] public bool Silent { get; set; } = false;
}
