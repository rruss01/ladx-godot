using Godot;

[Tool]
public partial class InstrumentPickup : Pickup
{
	private const string SheetPath = "res://assets/hud/weapons_items_hud.png";
	private const int SheetX0 = 18, SheetStep = 17, SheetY = 421;

	public override void _Ready()
	{
		if (!Engine.IsEditorHint())
		{
			int dungeon = Inventory.Instance.CurrentDungeon;
			if (dungeon >= 1 && dungeon <= 8)
			{
				Item = ItemId.Instrument1 + (dungeon - 1);
				OnceFlag = $"instrument:{dungeon}";
				SpriteOverride = new AtlasTexture
				{
					Atlas = GD.Load<Texture2D>(SheetPath),
					Region = new Rect2(SheetX0 + SheetStep * (dungeon - 1), SheetY, 16, 16),
				};
			}
		}
		base._Ready();
	}
}
