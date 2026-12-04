using Godot;

public partial class CollectiblesPanel : Control
{
	// Not a huge fan of this approach, but the editor panel and I aren't friends
	private const string SheetPath = "res://assets/hud/weapons_items_hud.png";
	private const string DigitPathFormat = "res://assets/hud/digits/digit_{0}.tres";
	private const string KeyShaderPath = "res://ui/key_out.gdshader";
	private const string CycleShaderPath = "res://ui/instrument_cycle.gdshader";

	private Color EmptyCellColor = Color.Color8(255, 255, 140);
	private const int CellH = 16;

	private static readonly Vector2I[] Row1Pos = [new(80, 8), new(96, 8), new(112, 8), new(136, 8)];
	private static readonly int[] Row1Width = [8, 8, 16, 24];

	private const int Row2Y = 24;
	private const int Row2X0 = 80;
	private const int Row2Step = 16;

	// Data_001_6BCF: where each instrument's top-left tile goes in the BG map ($9D00 + this).
	private static readonly int[] InstrumentBgOffset = [0x0F, 0x51, 0xB1, 0xEF, 0xEC, 0xAA, 0x4A, 0x0C];
	private const int RingTop = 48;

	private const int StripY = 338;
	private const int TradeY = 400;
	private const int InstrumentY = 421;

	private const int FlippersX = 1, MedicineX = 10, SeashellX = 19;
	private static readonly int[] KeyX = [52, 61, 70, 79]; // Tail, Angler, Face, Bird
	private const int SlimeKeyX = 88, GoldenLeafX = 105;
	private const int MapX = 122, CompassX = 131, BossKeyX = 158, SmallKeyX = 167;
	private const int StoneSlabX = 149;

	// Indexed by TradeItem (None = 0; no picture).
	private static readonly int[] TradeX = [0, 1, 18, 35, 69, 86, 103, 120, 137, 154, 171, 188, 205, 248, 265];

	private const int InstrumentPlaceholderX = 1;
	private const int InstrumentX0 = 18, InstrumentStep = 17;

	// Instrument color cycle
	private static readonly int[,] CycleColors =
	{
		{ 0x00A048, 0x004020 }, { 0x008870, 0x003830 }, { 0x0068A0, 0x003040 }, { 0x4040F8, 0x202068 },
		{ 0x6828F8, 0x301060 }, { 0x8010B8, 0x380850 }, { 0x900080, 0x400038 }, { 0xA80060, 0x480028 },
		{ 0xB80028, 0x480000 }, { 0xB83008, 0x501808 }, { 0xB84808, 0x502008 }, { 0xB86010, 0x502808 },
		{ 0xA87810, 0x483008 }, { 0x808010, 0x383808 }, { 0x589008, 0x284008 }, { 0x00A800, 0x004800 },
	};
	private const int CycleStepFrames = 8;
	private ShaderMaterial _cycleMaterial;
	private ShaderMaterial _digitMaterial;
	private int _cycleFrame;

	private Texture2D _sheet;
	private readonly Texture2D[] _digits = new Texture2D[10];

	private AtlasTexture _flippers, _medicine, _seashell, _slimeKey, _goldenLeaf;
	private AtlasTexture _map, _compass, _slab, _bossKey, _smallKey, _placeholder;
	private readonly AtlasTexture[] _keys = new AtlasTexture[4];
	private readonly AtlasTexture[] _trade = new AtlasTexture[TradeX.Length];
	private readonly AtlasTexture[] _instrument = new AtlasTexture[8];

	private sealed class Cell
	{
		public TextureRect Icon;
		public TextureRect[] Digits;
	}

	private readonly Cell[] _row1 = new Cell[4];
	private readonly Cell[] _row2 = new Cell[5];
	private readonly Cell[] _ring = new Cell[8];

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_sheet = GD.Load<Texture2D>(SheetPath);
		for (int i = 0; i < 10; i++)
			_digits[i] = GD.Load<Texture2D>(string.Format(DigitPathFormat, i));

		_digitMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(KeyShaderPath) };
		_digitMaterial.SetShaderParameter("key_color", new Vector3(1f, 1f, 140f / 255f));

		_cycleMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(CycleShaderPath) };
		ApplyCycle(0);

		LoadPictures();
		BuildCells();

		if (Inventory.Instance != null)
			Inventory.Instance.CollectiblesChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(Inventory.Instance))
			Inventory.Instance.CollectiblesChanged -= Refresh;
	}

	private AtlasTexture Atlas(int x, int y, int w, int h) =>
		new AtlasTexture { Atlas = _sheet, Region = new Rect2(x, y, w, h) };

	private void LoadPictures()
	{
		_flippers = Atlas(FlippersX, StripY, 8, 16);
		_medicine = Atlas(MedicineX, StripY, 8, 16);
		_seashell = Atlas(SeashellX, StripY, 8, 16);
		for (int i = 0; i < 4; i++) _keys[i] = Atlas(KeyX[i], StripY, 8, 16);
		_slimeKey = Atlas(SlimeKeyX, StripY, 8, 16);
		_goldenLeaf = Atlas(GoldenLeafX, StripY, 8, 16);
		_map = Atlas(MapX, StripY, 8, 16);
		_compass = Atlas(CompassX, StripY, 8, 16);
		_slab = Atlas(StoneSlabX, StripY, 8, 16);
		_bossKey = Atlas(BossKeyX, StripY, 8, 16);
		_smallKey = Atlas(SmallKeyX, StripY, 8, 16);

		for (int i = 1; i < TradeX.Length; i++) _trade[i] = Atlas(TradeX[i], TradeY, 16, 16);

		_placeholder = Atlas(InstrumentPlaceholderX, InstrumentY, 16, 16);
		for (int i = 0; i < 8; i++)
			_instrument[i] = Atlas(InstrumentX0 + InstrumentStep * i, InstrumentY, 16, 16);
	}

	private void BuildCells()
	{
		for (int i = 0; i < 4; i++)
			_row1[i] = MakeCell(Row1Pos[i], Row1Width[i], 8, DigitCountFor(Row1Width[i]), true);

		for (int i = 0; i < 5; i++)
		{
			int width = i < 4 ? 8 : 16;
			_row2[i] = MakeCell(new Vector2I(Row2X0 + Row2Step * i, Row2Y), width, 8, DigitCountFor(width), true);
		}

		// Trade items are 16x16 on a navy box. Make the navy see-through so the yellow shows.
		ShaderMaterial navyKey = new ShaderMaterial { Shader = GD.Load<Shader>(KeyShaderPath) };
		navyKey.SetShaderParameter("key_color", new Vector3(0f, 57f / 255f, 115f / 255f));
		_row1[2].Icon.Material = navyKey;
		_row1[2].Icon.Size = new Vector2(16, 16);

		for (int i = 0; i < 8; i++)
		{
			int off = InstrumentBgOffset[i];
			Vector2I pos = new Vector2I(off % 32 * 8, RingTop + off / 32 * 8);
			_ring[i] = MakeCell(pos, 16, 16, 1, false);
		}
	}

	private static int DigitCountFor(int width) => (width - 8) / 8;

	private Cell MakeCell(Vector2I pos, int width, int iconWidth, int digitCount, bool background)
	{
		if (background)
			AddChild(new ColorRect
			{
				Color = EmptyCellColor,
				Position = pos,
				Size = new Vector2(width, CellH),
				MouseFilter = MouseFilterEnum.Ignore,
			});

		Cell cell = new Cell { Icon = NewRect(pos, new Vector2(iconWidth, CellH)) };
		cell.Digits = new TextureRect[digitCount];

		int digitX = background ? iconWidth : 8;
		for (int i = 0; i < digitCount; i++)
		{
			cell.Digits[i] = NewRect(pos + new Vector2I(digitX + 8 * i, 8), new Vector2(8, 8));

			if (background)
				cell.Digits[i].Material = _digitMaterial;
		}
		return cell;
	}

	private TextureRect NewRect(Vector2 pos, Vector2 size)
	{
		TextureRect rect = new TextureRect
		{
			Position = pos,
			Size = size,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = TextureFilterEnum.Nearest,
			MouseFilter = MouseFilterEnum.Ignore,
			Visible = false,
		};
		AddChild(rect);
		return rect;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsVisibleInTree())
		{
			_cycleFrame = 0;
			return;
		}

		_cycleFrame++;
		ApplyCycle(_cycleFrame / CycleStepFrames % (CycleColors.GetLength(0)));
	}

	private void ApplyCycle(int step)
	{
		_cycleMaterial.SetShaderParameter("light_color", ToRgb(CycleColors[step, 0]));
		_cycleMaterial.SetShaderParameter("dark_color", ToRgb(CycleColors[step, 1]));
	}

	// 0xRRGGBB -> 0..1 floats. Plain vec3 uniforms so 2D rendering uses the numbers as written.
	private static Vector3 ToRgb(int rgb) =>
		new Vector3(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

	// Public so InventoryMenu can refresh it when it opens (and on the signal).
	public void Refresh()
	{
		Inventory inv = Inventory.Instance;
		if (inv == null || _row1[0] == null)
			return;

		// Row 1
		SetCell(_row1[0], inv.HasFlippers ? _flippers : null);
		SetCell(_row1[1], inv.HasMedicine ? _medicine : null);
		SetCell(_row1[2], inv.Trade != TradeItem.None ? _trade[(int)inv.Trade] : null);
		SetCell(_row1[3], inv.Seashells > 0 ? _seashell : null, Mathf.Min(inv.Seashells, 99));

		// Row 2 changes with CurrentMap.
		if (inv.CurrentDungeon >= 0)
			RefreshDungeonRow(inv);
		else
			RefreshOverworldRow(inv);

		// Instruments are dungeons 1-8. (Color Dungeon = 0)
		for (int i = 0; i < 8; i++)
			SetInstrument(i, inv.HasInstrument(i + 1));
	}

	private void RefreshOverworldRow(Inventory inv)
	{
		KeyItems[] keys = [KeyItems.TailKey, KeyItems.AnglerKey, KeyItems.FaceKey, KeyItems.BirdKey];
		for (int i = 0; i < 4; i++)
			SetCell(_row2[i], inv.HasKey(keys[i]) ? _keys[i] : null);

		// The original keeps golden leaves and the Slime Key in one counter (6 = Slime Key).
		// We store them separately, so the Slime Key wins when you have it.
		if (inv.HasKey(KeyItems.SlimeKey))
			SetCell(_row2[4], _slimeKey);
		else
			SetCell(_row2[4], inv.GoldenLeaves > 0 ? _goldenLeaf : null, inv.GoldenLeaves);
	}

	private void RefreshDungeonRow(Inventory inv)
	{
		DungeonItems d = inv.GetDungeon(inv.CurrentDungeon);
		SetCell(_row2[0], d.Map ? _map : null);
		SetCell(_row2[1], d.Compass ? _compass : null);
		SetCell(_row2[2], d.StoneSlab ? _slab : null);
		SetCell(_row2[3], d.BossKey ? _bossKey : null);
		SetCell(_row2[4], d.SmallKeys > 0 ? _smallKey : null, Mathf.Min(d.SmallKeys, 9));
	}

	// icon == null empties the cell. count < 0 means "no number".
	private void SetCell(Cell cell, Texture2D icon, int count = -1)
	{
		cell.Icon.Texture = icon;
		cell.Icon.Visible = icon != null;

		for (int i = 0; i < cell.Digits.Length; i++)
		{
			bool on = icon != null && count >= 0;
			cell.Digits[i].Visible = on;
			if (!on)
				continue;

			int place = cell.Digits.Length - 1 - i;      // 0 = ones, 1 = tens
			cell.Digits[i].Texture = _digits[place == 0 ? count % 10 : count / 10 % 10];
		}
	}

	// An instrument not in the Inventory is blank square numbered with its dungeon.
	private void SetInstrument(int index, bool owned)
	{
		Cell cell = _ring[index];
		cell.Icon.Texture = owned ? _instrument[index] : _placeholder;
		// same cycle as instruments
		cell.Icon.Material = _cycleMaterial;
		cell.Icon.Visible = true;

		cell.Digits[0].Visible = !owned;
		if (!owned)
			cell.Digits[0].Texture = _digits[index + 1];
	}
}
