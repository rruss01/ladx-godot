using Godot;

public partial class Player
{
	private const int SongTicks = 255;
	private const int NoteEvery = 24;
	private const int NoteLife = 56;

	[Export] public AudioStream[] InstrumentSongs { get; set; } = new AudioStream[8];
	[Export] public AudioStream InstrumentWarpSound { get; set; }
	[Export] public Texture2D NoteTexture { get; set; }

	private int _noteCount;
	private bool _hintOpen, _hintDone;

	private void UpdatePlayingInstrument()
	{
		ShowFrame(PoseOr("get-item", "item-down"), 0);
		int dungeon = Inventory.Instance.CurrentDungeon;

		if (_stateTicks == 1)
		{
			_noteCount = 0;
			_hintOpen = _hintDone = false;
			MusicManager.Instance?.PlayJingle(InstrumentSongs[dungeon - 1]);
		}

		if (_stateTicks < SongTicks)
		{
			if ((_stateTicks - 1) % NoteEvery == 0)
				SpawnNote();
			return;
		}

		if (_stateTicks == SongTicks)
			Sfx.Play(InstrumentWarpSound);

		if (!_hintOpen && !_hintDone)
		{
			string key = $"DLG_{0x150 + dungeon - 1:X3}";
			if (TextBox.Instance.OpenKey(key))
			{
				_hintOpen = true;
				TextBox.Instance.Connect(TextBox.SignalName.Finished,
					Callable.From(() => { _hintOpen = false; _hintDone = true; }),
					(uint)GodotObject.ConnectFlags.OneShot);
			}
			return;
		}

		if (_hintDone)
		{
			_hintDone = false;
			MapManager.Instance?.LeaveDungeon();
            ChangeState(PlayerState.Normal);
		}
	}

	private void SpawnNote()
	{
		if (NoteTexture == null || _heldIcon == null)
			return;
		bool left = (++_noteCount & 1) == 1;
		Vector2 start = _heldIcon.GlobalPosition + new Vector2(left ? -6 : 10, -8);
		Vector2 velocity = new Vector2(left ? -4 : 4, -3) / 16f;

		Sprite2D note = new() { Texture = NoteTexture, GlobalPosition = start, ZIndex = 2,
			FlipH = GD.Randi() % 2 == 0 };
		GetParent().AddChild(note);
		Tween t = note.CreateTween();
		t.TweenProperty(note, "global_position", start + velocity * NoteLife, NoteLife / 60.0);
		t.TweenCallback(Callable.From(note.QueueFree));
	}
}