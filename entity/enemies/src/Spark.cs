using Godot;

public partial class Spark : Enemy
{
	[Export] public bool Clockwise { get; set; }
	public override bool CountsForRoomClear => false;

	private const int SpeedPerTick = 16;
	private const int CornerDelayTicks = 9;
	private const int CornerTurnTick = 6;

	private static readonly Vector2I[] CounterClockwiseMoves =
		{ Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up };
	private static readonly Vector2I[] ClockwiseMoves =
		{ Vector2I.Right, Vector2I.Up, Vector2I.Left, Vector2I.Down };

	private int _turn;
	private int _cornerTicks;

	public Spark()
	{
		ContactDamage = 1;
	}

	public override void _Ready()
	{
		base._Ready();
		IgnoresSword = true;
		GlobalPosition += new Vector2(0, Clockwise ? 3 : -3);
		Speed = CurrentMove() * SpeedPerTick;
	}

	protected override void Think()
	{
		Slide(Speed);

		if (_cornerTicks > 0)
			_cornerTicks--;

		if (WallAt(CurrentMove(), SmallReach))
		{
			_turn = (_turn + 1) & 3;
		}
		else if (_cornerTicks > 0)
		{
			if (_cornerTicks == CornerTurnTick)
				_turn = (_turn - 1) & 3;
		}
		else if (!WallAt(Vector2I.Right, SmallReach) && !WallAt(Vector2I.Left, SmallReach)
			&& !WallAt(Vector2I.Up, SmallReach) && !WallAt(Vector2I.Down, SmallReach))
		{
			_cornerTicks = CornerDelayTicks;
		}

		Speed = CurrentMove() * SpeedPerTick;

		if (Sprite != null)
			Sprite.Frame = (int)((Engine.GetPhysicsFrames() >> 1) & 1);
	}

	private Vector2I CurrentMove() => (Clockwise ? ClockwiseMoves : CounterClockwiseMoves)[_turn];
}
