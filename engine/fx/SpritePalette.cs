using Godot;

// Three destination colors for the palette-swap shader (slots 1..3).
public readonly record struct SpritePalette(Color Slot1, Color Slot2, Color Slot3)
{
	// Tunics: only slot 2 changes. Outline and skin stay as painted in the art.
	// (Use your sheet's real colors here, not the GBC ones, to leave the art unchanged.)
	private static readonly Color Outline = new("#000000");
	private static readonly Color Skin    = new("#FFBD8C");

	public static readonly SpritePalette RedTunic  = new(Outline, new Color("#FF0929"), Skin);
	public static readonly SpritePalette GoldTunic = new(Outline, new Color("#DEAD21"), Skin);
	public static readonly SpritePalette BlueTunic = new(Outline, new Color("#1880F8"), Skin);

	// From the "red/orange objects" palette: outline orange, tunic red, skin black.
	public static readonly SpritePalette Hurt = new(new Color("#F8B030"), new Color("#D80000"), new Color("#000000"));

	public static SpritePalette ForTunic(int tunicType) => tunicType switch
	{
		1 => GoldTunic,
		2 => BlueTunic,
		_ => RedTunic,
	};

	public void Apply(ShaderMaterial m)
	{
		m.SetShaderParameter("dst0", Slot1);
		m.SetShaderParameter("dst1", Slot2);
		m.SetShaderParameter("dst2", Slot3);
	}
}
