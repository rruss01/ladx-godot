using Godot;

public abstract partial class MoldormBase : Enemy
{
	private static readonly int[] SpeedX = { 16, 14, 12, 6, 0, -6, -12, -14, -16, -14, -12, -6, 0, 6, 12, 14 };

	private const int BounceTurnTicks = 16;

	protected int Angle;
	private int _turn;
	private int _steerTicks;
	private int _turnTicks;

	protected abstract int SteerEveryTicks { get; }

	protected abstract void ShowHead(int angle);

	protected void CountDownTimers()
	{
		if (_steerTicks > 0) _steerTicks--;
		if (_turnTicks > 0) _turnTicks--;
	}

	protected void Crawl()
	{
		bool hitX = false, hitY = false;
		if (FlashTicks == 0)
		{
			hitX = Move(new Vector2I(Speed.X, 0));
			hitY = Move(new Vector2I(0, Speed.Y));
		}

		if (hitX || hitY)
		{
			if (hitX && Speed.X > 0) Angle = 8;
			else if (hitX) Angle = 0;
			else if (Speed.Y < 0) Angle = 4;
			else Angle = 12;

			if (Random(1) == 0)
				_turn = -_turn;
			_turnTicks = BounceTurnTicks;
		}

		if (_steerTicks == 0)
		{
			_steerTicks = SteerEveryTicks;
			Angle = (Angle + _turn) & 15;
			ShowHead(Angle);
			Speed = new Vector2I(SpeedX[Angle], SpeedX[(Angle - 4) & 15]);
		}

		if (_turnTicks == 0)
		{
			_turnTicks = 16 + Random(31);
			_turn = Random(2) - 1;
		}
	}
}
