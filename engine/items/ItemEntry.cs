using Godot;

[Tool]
[GlobalClass]
public partial class ItemEntry : Resource
{
	[Export] public ItemId Id { get; set; }
	[Export] public Texture2D WorldSprite { get; set; }
	[Export] public AudioStream GetSound { get; set; }
	// true: play specified fanfare; false: default jingle
	[Export] public bool GetSoundIsFanfare { get; set; }
}
