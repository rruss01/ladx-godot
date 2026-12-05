using System.Collections.Generic;
using Godot;

public partial class InventoryMenu : CanvasLayer
{
	[Export] public GridContainer Grid { get; set; }
	[Export] public Control Cursor { get; set; }
	[Export] public Vector2 CursorOffset { get; set; } = Vector2.Zero;
	[Export] public Hud BottomBar { get; set; }
	[Export] public Texture2D EmptySlotTexture { get; set; }
	[Export] public CollectiblesPanel Collectibles;
	[Export] public StatusWindow Status { get; set; }
	[Export] public PushSelectPrompt PushSelect { get; set; }

	[ExportGroup("Sound Effects")]
	[Export] public AudioStream MenuOpen { get; set; }
	[Export] public AudioStream MenuClose { get; set; }
	[Export] public AudioStream CursorMove { get; set; }
	[Export] public AudioStream CursorSelect { get; set; }
	[Export] public StringName Bus { get; set; } = "Master";

	[ExportGroup("Fade to white (frames)")]
	[Export] public int FadeOutFrames { get; set; } = 16;  // screen -> white
	[Export] public int HoldFrames { get; set; } = 12;     // fully white; menu swaps here
	[Export] public int FadeInFrames { get; set; } = 16;   // white -> new screen
	// Number of brightness levels in each fade. 0 = smooth fade.
	[Export] public int FadeSteps { get; set; } = 6;

	private enum Phase { None, FadeOut, Hold, FadeIn }

	private readonly List<TextureRect> _icons = new();
	private readonly List<AmmoDigits> _digits = new();
	private bool _open;
	private int _selected;

	private Phase _phase = Phase.None;
	private bool _opening;
	private int _frame;
	private ColorRect _fade;

	public override void _Ready()
	{
		// Keep running while the tree is paused, so menu can close
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;

		foreach (Node child in Grid.GetChildren())
			if (child is TextureRect icon) {
				_icons.Add(icon);
				_digits.Add(icon.GetNodeOrNull<AmmoDigits>("AmmoDigits"));
			}
				
		if (_icons.Count < Inventory.ItemSlots)
			GD.PushWarning($"InventoryMenu: found {_icons.Count} TextureRect slots under Grid, expected {Inventory.ItemSlots}.");

		_fade = new ColorRect
		{
			Color = new Color(1, 1, 1, 0),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Visible = false,
		};
		CanvasLayer fadeLayer = new CanvasLayer { Layer = 100, ProcessMode = ProcessModeEnum.Always };
		fadeLayer.AddChild(_fade);
		GetParent().CallDeferred(Node.MethodName.AddChild, fadeLayer);
	}
	
	private void PlaySound(AudioStream stream) {
		if (stream == null)
			return;
 
		AudioStreamPlayer player = new AudioStreamPlayer { Stream = stream, Bus = Bus };
		player.Finished += player.QueueFree;
		AddChild(player);
		player.Play();
	}

	public override void _Process(double delta)
	{
		// Keep the cursor on the selected slot (stays correct after the grid's layout settles).
		if (_open && _icons.Count > 0)
			Cursor.GlobalPosition = _icons[_selected].GlobalPosition + CursorOffset;

		// Ignore all input while a fade is running.
		if (_phase != Phase.None)
			return;

		if (!_open) {
			// Don't open mid-screen-scroll: the camera has the tree paused then.
			if (Input.IsActionJustPressed("start") && !GetTree().Paused) {
				BeginTransition(opening: true);
				PlaySound(MenuOpen);
			}
			if (PushSelect != null) PushSelect.Visible = false;
			return;
		}
		
		if (PushSelect != null)
			PushSelect.Visible = _open && _phase == Phase.None && !(Status != null && Status.Busy);
		if (Status != null && Status.Busy)
			return;

		if (Input.IsActionJustPressed("start")) { BeginTransition(opening: false); PlaySound(MenuClose); return; }

		if (Input.IsActionJustPressed("ui_right")) { Move(1, 0); PlaySound(CursorMove); }
		if (Input.IsActionJustPressed("ui_left")) { Move(-1, 0); PlaySound(CursorMove); }
		if (Input.IsActionJustPressed("ui_down")) { Move(0, 1); PlaySound(CursorMove); }
		if (Input.IsActionJustPressed("ui_up")) { Move(0, -1); PlaySound(CursorMove); }

		if (Input.IsActionJustPressed("button_b")) { EquipSelected(ItemButton.B); PlaySound(CursorSelect); }
		if (Input.IsActionJustPressed("button_a")) { EquipSelected(ItemButton.A); PlaySound(CursorSelect); }
	}

	// The fade is counted in fixed physics ticks so its length doesn't depend on frame rate.
	public override void _PhysicsProcess(double delta)
	{
		if (_open && _phase == Phase.None)
			Status?.Tick(Input.IsActionPressed("select"), Input.IsActionJustPressed("select"));
	
		if (_phase == Phase.None)
			return;

		_frame++;

		switch (_phase)
		{
			case Phase.FadeOut:
				SetFade(FadeLevel(_frame, FadeOutFrames, rising: true));
				if (_frame >= FadeOutFrames)
				{
					_phase = Phase.Hold;
					_frame = 0;
					SwapScreens(); // screen is fully white
				}
				break;

			case Phase.Hold:
				if (_frame >= HoldFrames) {
					_phase = Phase.FadeIn;
					_frame = 0;
				}
				break;

			case Phase.FadeIn:
				SetFade(FadeLevel(_frame, FadeInFrames, rising: false));
				if (_frame >= FadeInFrames)
					FinishTransition();
				break;
		}
	}

	private void BeginTransition(bool opening)
	{
		if (opening && _icons.Count == 0)
			return; // nothing to select; opening would just freeze the game

		_opening = opening;
		_phase = Phase.FadeOut;
		_frame = 0;
		_fade.Size = GetViewport().GetVisibleRect().Size;

		if (opening)
			GetTree().Paused = true; // freeze the game as soon as the fade starts
	}

	// Runs once, while the screen is completely white.
	private void SwapScreens()
	{
		if (_opening)
		{
			_open = true;
			Visible = true;
			BottomBar?.SetMenuOpen(true);
			Status?.ResetHidden();
			Refresh();
		}
		else
		{
			_open = false;
			Visible = false;
			BottomBar?.SetMenuOpen(false);
			Status?.ResetHidden();
		}
	}

	private void FinishTransition()
	{
		SetFade(0f);
		_phase = Phase.None;

		// When closing, the game stays frozen until the fade-in has finished.
		if (!_opening)
			GetTree().Paused = false;
	}

	// Brightness (0..1) of the white overlay after 'frame' ticks of a fade lasting 'total' ticks.
	private float FadeLevel(int frame, int total, bool rising)
	{
		float p = Mathf.Clamp((float)frame / Mathf.Max(1, total), 0f, 1f);

		if (FadeSteps <= 0)
			return rising ? p : 1f - p;

		// Quantize to FadeSteps levels: rounds up going to white, down coming back.
		return rising
			? Mathf.Ceil(p * FadeSteps) / FadeSteps
			: 1f - Mathf.Floor(p * FadeSteps) / FadeSteps;
	}

	private void SetFade(float alpha)
	{
		_fade.Color = new Color(1, 1, 1, alpha);
		_fade.Visible = alpha > 0f;
	}

	private void Move(int dx, int dy) {
		int columns = Grid.Columns;
		int count = Inventory.ItemSlots;
	
		if (dx != 0) {
			_selected = (_selected + dx + count) % count;
			return;
		}
		if (dy != 0) {
			int column = _selected % columns;
			int row = _selected / columns;
			int rows = (count - column + columns - 1) / columns;
			row = (row + dy + rows) % rows;
			_selected = row * columns + column;
		}
	}

	private void EquipSelected(ItemButton button)
	{
		Inventory.Instance.Equip(_selected, button);
		Refresh();
	}

	private void Refresh()
	{
		for (int i = 0; i < _icons.Count && i < Inventory.ItemSlots; i++) {
			ItemData item = Inventory.Instance.GetSlot(i);
			_icons[i].Texture = item?.Icon ?? EmptySlotTexture;
			_digits[i]?.SetCount(item?.GetCount() ?? -1);
		}
	}
}
