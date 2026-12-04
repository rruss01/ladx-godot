using Godot;

// The blinking "PUSH SELECT" notice. It tells the player that holding Select on this screen
// brings up the status window (tunic, heart pieces, photos).
//
// Your sheet has two 80x16 pictures for it: one with the words and one without. Both keep the
// red arrows at the ends, so the arrows stay put and only the words blink. We just swap
// between the two pictures on a timer (see the timing note below).
//
// Only the BOTTOM HALF of each picture is visible in the game (the sheet shows the whole
// 16-pixel sprite), so we use just its lower 8 rows. The dark blue is see-through in the game,
// so key_out.gdshader (same one the trade items use) removes it.
//
// Default spot: the bottom 8 px of the screen (x = 75, y = 136), right under where the
// status window starts when it slides up. The exact original position isn't in the
// disassembly I searched, so move it with ScreenPosition if it's off.
public partial class PushSelectPrompt : Control
{
	private const string SheetPath = "res://assets/hud/weapons_items_hud.png";

	private static readonly Rect2 WithText = new(397, 255, 80, 8);
	private static readonly Rect2 NoText = new(397, 272, 80, 8);

	// Timing, from the disassembly (bank 20, func_020_62DE, called every frame while the menu
	// is interactive): a counter ticks once per frame and, every 16 frames, bumps a second
	// counter. When that second counter's low two bits are 0 only the two arrows are drawn;
	// otherwise the whole banner is. So the cycle is 4 x 16 = 64 frames: words OFF for 16,
	// then ON for 48. Both counters start at 0 when the menu opens, so it begins in the OFF part.
	private const int StepFrames = 16;
	private const int StepsPerCycle = 4;

	[Export] public Vector2 ScreenPosition { get; set; } = new Vector2(75, 136);

	private TextureRect _rect;
	private AtlasTexture _on, _off;
	private int _frame;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Position = ScreenPosition;
		Size = WithText.Size;

		Texture2D sheet = GD.Load<Texture2D>(SheetPath);
		_on = new AtlasTexture { Atlas = sheet, Region = WithText };
		_off = new AtlasTexture { Atlas = sheet, Region = NoText };

		_rect = new TextureRect
		{
			Size = WithText.Size,
			Texture = _on,
			Material = NavyKey(),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		AddChild(_rect);
	}

	// key_out.gdshader with its key colour set explicitly to the sheet's navy (0, 57, 115),
	// so this doesn't depend on the shader's default value.
	private static ShaderMaterial NavyKey()
	{
		ShaderMaterial mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/key_out.gdshader") };
		mat.SetShaderParameter("key_color", new Vector3(0f, 57f / 255f, 115f / 255f));
		return mat;
	}

	// Physics ticks are 60 per second, so counting them keeps the blink the same speed on any
	// monitor. Godot only calls this while the node is allowed to process; because
	// InventoryMenu is ProcessMode.Always, this keeps running while the game is paused.
	public override void _PhysicsProcess(double delta)
	{
		// The original only advances its counters while the menu is idle, so we pause while
		// hidden (e.g. while the status window is out) and carry on afterwards.
		if (!Visible)
			return;

		_frame++;
		bool on = (_frame / StepFrames) % StepsPerCycle != 0;
		_rect.Texture = on ? _on : _off;
	}

	// Call when the menu opens: the original zeroes its counters there.
	public void Restart()
	{
		_frame = 0;
		if (_rect != null)
			_rect.Texture = _off;
	}
}
