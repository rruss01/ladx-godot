using Godot;

public partial class StatusWindow : Control
{
	private const string SheetPath = "res://assets/hud/weapons_items_hud.png";

	// ---- Sheet rectangles (pixels) ----
	private static readonly Rect2 TemplateRect = new(330, 287, 80, 32);
	private static readonly Vector2[] TunicXY = [new(411, 287), new(444, 287), new(477, 287)];   // Green, Red, Blue (32x16)
	private static readonly Vector2[] HeartXY = [new(411, 304), new(428, 304), new(445, 304), new(462, 304)]; // 0..3 pieces (16x16)
	private const int DigitX0 = 330, DigitY = 321, DigitStep = 9;                                // 0..9, 8x8 each

	// ---- Where each part goes INSIDE the window ----
	private static readonly Vector2 TunicPos = new(0, 0);
	private static readonly Vector2 HeartPos = new(40, 0);
	private static readonly Vector2 HeartDigitPos = new(56, 8);
	private static readonly Vector2 PhotoTensPos = new(24, 24);
	private static readonly Vector2 PhotoOnesPos = new(32, 24);

	// ---- Position and motion (original values) ----
	private const float ScreenX = 75;      // sprite X $53 minus 8
	private const int OamHidden = 0x90;    // starting Y
	private const int OamShown = 0x78;     // resting Y
	private const int Step = 4;            // pixels per frame
	private const int OamYOffset = 16;     // sprite Y is 16 greater than the screen Y

	private enum State { Hidden, Rising, Held, Falling }

	private State _state = State.Hidden;
	private int _oamY = OamHidden;

	private Texture2D _sheet;
	private TextureRect _tunic, _heart, _heartDigit, _photoTens, _photoOnes;
	private readonly AtlasTexture[] _digits = new AtlasTexture[10];
	private readonly AtlasTexture[] _tunics = new AtlasTexture[3];
	private readonly AtlasTexture[] _hearts = new AtlasTexture[4];

	// The menu checks this to ignore the cursor and buttons while the window is out.
	public bool Busy => _state != State.Hidden;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Size = TemplateRect.Size;
		Visible = false;

		_sheet = GD.Load<Texture2D>(SheetPath);

		for (int i = 0; i < 10; i++) _digits[i] = Atlas(DigitX0 + DigitStep * i, DigitY, 8, 8);
		for (int i = 0; i < 3; i++) _tunics[i] = Atlas((int)TunicXY[i].X, (int)TunicXY[i].Y, 32, 16);
		for (int i = 0; i < 4; i++) _hearts[i] = Atlas((int)HeartXY[i].X, (int)HeartXY[i].Y, 16, 16);

		// Order matters: later children draw on top, so the template goes first.
		AddRect(Vector2.Zero, TemplateRect.Size).Texture = Atlas((int)TemplateRect.Position.X, (int)TemplateRect.Position.Y, 80, 32);
		_tunic = AddRect(TunicPos, new Vector2(32, 16));
		_heart = AddRect(HeartPos, new Vector2(16, 16));
		_heartDigit = AddRect(HeartDigitPos, new Vector2(8, 8));
		_photoTens = AddRect(PhotoTensPos, new Vector2(8, 8));
		_photoOnes = AddRect(PhotoOnesPos, new Vector2(8, 8));

		Place();
	}

	private AtlasTexture Atlas(int x, int y, int w, int h) =>
		new AtlasTexture { Atlas = _sheet, Region = new Rect2(x, y, w, h) };

	private TextureRect AddRect(Vector2 pos, Vector2 size)
	{
		TextureRect rect = new TextureRect
		{
			Position = pos,
			Size = size,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		AddChild(rect);
		return rect;
	}

	public void Tick(bool held, bool justPressed)
	{
		switch (_state)
		{
			case State.Hidden:
				// Hide on the tick AFTER it finished sliding, so the last frame is drawn.
				Visible = false;
				if (justPressed)
				{
					Refresh();
					_oamY = OamHidden;
					_state = State.Rising;
					Visible = true;
					Place();
				}
				break;

			case State.Rising:
				// Draw first, then move: the original renders before it updates.
				Place();
				if (!held)
				{
					_state = State.Falling;      // let go early: slide back from where it is
				}
				else
				{
					int next = _oamY - Step;
					if (next >= OamShown) _oamY = next;
					else { _oamY = OamShown; _state = State.Held; }
				}
				break;

			case State.Held:
				Place();
				if (!held) _state = State.Falling;
				break;

			case State.Falling:
				Place();
				_oamY += Step;
				if (_oamY >= OamHidden)
				{
					_oamY = OamHidden;
					_state = State.Hidden;
				}
				break;
		}
	}

	// Snap shut with no animation (used when the menu closes or is reopened).
	public void ResetHidden()
	{
		_state = State.Hidden;
		_oamY = OamHidden;
		Visible = false;
	}

	private void Place() => Position = new Vector2(ScreenX, _oamY - OamYOffset);

	public void Refresh()
	{
		Inventory inv = Inventory.Instance;
		if (inv == null || _tunic == null)
			return;

		_tunic.Texture = _tunics[Mathf.Clamp((int)inv.Tunic, 0, 2)];

		// Four heart pieces make a full container (and reset to 0), so the screen shows 0-3.
		int pieces = Mathf.Clamp(inv.HeartPieces, 0, 3);
		_heart.Texture = _hearts[pieces];
		_heartDigit.Texture = _digits[pieces];

		// Photos are 0-12. The tens digit is always shown, so 7 reads "07".
		int photos = Mathf.Clamp(inv.Photos, 0, 12);
		_photoTens.Texture = _digits[photos / 10];
		_photoOnes.Texture = _digits[photos % 10];
	}
}
