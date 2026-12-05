using Godot;

[Tool]
[GlobalClass]
public partial class ItemEntry : Resource
{
	[Export] public ItemId Id { get; set; }
	[Export] public Texture2D WorldSprite { get; set; }
	[Export(PropertyHint.MultilineText)] public string Message { get; set; } = "";
}
