using Godot;

// One line of a MusicRegions legend: "the letter M means the Mabe Village song".
// It is its own file because Godot only lets a script class be used as a Resource
// in the Inspector when the class name matches the file name.
[GlobalClass]
public partial class MusicRegionEntry : Resource
{
	[Export] public string Letter { get; set; } = "";
	[Export] public MusicTrack Track { get; set; }
}
