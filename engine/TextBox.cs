using System.Collections.Generic;
using System.Text;
using Godot;

// Usage from anywhere:  TextBox.Instance.Open("Hello!");
public partial class TextBox : CanvasLayer
{
	public static TextBox Instance { get; private set; }

	// Emitted after the box has closed and the game has resumed.
	// An NPC can wait for this before doing something else (giving an item, etc.).
	[Signal] public delegate void FinishedEventHandler();

	[Export] public ColorRect Box { get; set; }
	[Export] public Label TextLabel { get; set; }
	[Export] public Label Arrow { get; set; }
	[Export] public Player Player { get; set; }
	[Export] public ScreenScroller Scroller { get; set; }

	[ExportGroup("Timing (physics ticks)")]
	[Export] public int TicksPerLetter { get; set; } = 2;
	[Export] public int CooldownTicks { get; set; } = 24;

	public const int LineLength = 16;
	public const int LinesPerPage = 2;

	// Screen positions of the box, from the original's tile rows 1 and 10.
	private static readonly Vector2 TopPosition = new(8, 8);
	private static readonly Vector2 BottomPosition = new(8, 80);

	private enum Phase
	{
		Closed,
		Printing,    // letters are appearing
		WaitingForA, // the page is full; waiting for the player
		Closing,     // hidden, but the game unpauses on the next tick (see Close)
	}

	private Phase _phase = Phase.Closed;
	private readonly List<string> _lines = new();
	private int _pageStart;  // index in _lines of the page's first line
	private int _shown;      // how many characters of this page are visible
	private int _tick;       // counts up to TicksPerLetter
	private int _cooldown;
	
	[ExportGroup("Sounds")] 
	[Export] public AudioStream CharacterSound { get; set; }
	[Export] public AudioStream TextDoneSound { get; set; }

	public bool IsOpen => _phase != Phase.Closed;
	private int _frameCounter;

	public override void _Ready()
	{
		Instance = this;
		Arrow.Text = "\u2193";

		// The box pauses the game, so it has to keep running while paused,
		// or it could never close. Same trick as InventoryMenu and ScreenScroller.
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;
	}

	// Opens the box with the given text. Returns false if it can't open right now.
	// atBottom: leave it null to use the original's rule. Pass true or false for
	// the few characters that force a position (Crazy Tracy, Madam MeowMeow).
	public bool Open(string text, bool? atBottom = null)
	{
		if (IsOpen || _cooldown > 0 || string.IsNullOrEmpty(text))
			return false;

		// Something else already has the game paused (a screen scroll or
		// the inventory menu). Opening now would fight over the pause.
		if (GetTree().Paused)
			return false;

		SplitIntoLines(text);

		bool bottom = atBottom ?? PlayerInTopHalf();
		Box.Position = bottom ? BottomPosition : TopPosition;

		_pageStart = 0;
		StartPage();

		Visible = true;
		GetTree().Paused = true;
		return true;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_cooldown > 0)
			_cooldown--;
			
		_frameCounter++;
		bool morePages = _pageStart + LinesPerPage < _lines.Count;
		Arrow.Visible = _phase == Phase.WaitingForA && morePages && (_frameCounter & 0x10) == 0;
		
		switch (_phase)
		{
			case Phase.Closed:
				return;

			case Phase.Printing:
				// Reveal one more character every TicksPerLetter ticks.
				_tick++;
				if (_tick < TicksPerLetter)
					return;
				_tick = 0;

				_shown++;
				Redraw();
				PlaySound(CharacterSound);

				if (_shown >= PageLength()) {
					_phase = Phase.WaitingForA;
					PlaySound(TextDoneSound);
				}
					
				break;

			case Phase.WaitingForA:
				if (!Input.IsActionJustPressed("button_a") && !Input.IsActionJustPressed("button_b"))
					return;

				_pageStart += LinesPerPage;
				if (_pageStart < _lines.Count)
					StartPage();
				else
					Close();
				break;

			case Phase.Closing:
				_phase = Phase.Closed;
				_cooldown = CooldownTicks;
				GetTree().Paused = false;
				EmitSignal(SignalName.Finished);
				break;
		}
	}
	
	private void SplitIntoLines(string text) {
		_lines.Clear();
		string rest = text;

		while (rest.Length > LineLength)
		{
			int lineLength = -1, cutAt = -1;

			for (int i = 0; i < LineLength; i++)
			{
				if (rest[i] == ' ') { lineLength = i; cutAt = i + 1; }     // break before the space, skip it
				else if (rest[i] == '-') { lineLength = i + 1; cutAt = i + 1; } // break after the hyphen, keep it
			}

			// If character 17 is a space, the first 16 fit exactly.
			if (rest[LineLength] == ' ') { lineLength = LineLength; cutAt = LineLength + 1; }

			// No place to break: cut at 16. (The original refuses to build in this case.)
			if (lineLength < 0) { lineLength = LineLength; cutAt = LineLength; }

			_lines.Add(rest.Substring(0, lineLength).PadRight(LineLength));
			rest = rest.Substring(cutAt);
		}

		if (rest.Length > 0)
			_lines.Add(rest);
	}

	private void StartPage()
	{
		_shown = 0;
		_tick = 0;
		TextLabel.Text = "";
		_phase = Phase.Printing;
	}

	// Hides the box, but waits one more tick before unpausing.
	private void Close()
	{
		Visible = false;
		TextLabel.Text = "";
		_phase = Phase.Closing;
	}

	// Total characters on the current page (1 or 2 lines).
	private int PageLength()
	{
		int length = 0;
		for (int i = _pageStart; i < _pageStart + LinesPerPage && i < _lines.Count; i++)
			length += _lines[i].Length;
		return length;
	}

	private void Redraw()
	{
		StringBuilder sb = new StringBuilder();
		int remaining = _shown;

		for (int i = 0; i < LinesPerPage; i++)
		{
			int index = _pageStart + i;
			if (index >= _lines.Count)
				break;

			string line = _lines[index];
			int take = Mathf.Min(remaining, line.Length);

			if (i > 0)
				sb.Append('\n');
			sb.Append(line, 0, take);
			remaining -= take;
		}

		TextLabel.Text = sb.ToString();
	}

	private bool PlayerInTopHalf()
	{
		if (Player == null || Scroller == null)
			return false;

		// The camera is anchored top-left, so its position is the current
		// room's top-left corner. Subtracting it gives player's Y inside the room.
		float roomTop = Scroller.GlobalPosition.Y;
		float playerY = Player.GlobalPosition.Y - roomTop;

		return playerY < Scroller.RoomSize.Y / 2f;
	}
	
	public void PlaySound(AudioStream sound)
	{
		if (sound == null)
			return;

		AudioStreamPlayer p = new AudioStreamPlayer { Stream = sound };
		p.Finished += p.QueueFree;
		AddChild(p);
		p.Play();
	}
}
