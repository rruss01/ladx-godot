using Godot;
using System;

public partial class BladeTrap : Enemy
{
	[Export] public AudioStream LaunchSound { get; set; }
	[Export] public AudioStream StopSound { get; set; }

	public override bool CountsForRoomClear => false;

	private const int SightRange = 18;
	private const int HorizontalChargeTicks = 24;
	private const int VerticalChargeTicks = 16;
	private const int ChargeSpeed = 32;
	private const int WaitTicks = 32;
	private const int ReturnSpeed = 8;

	private Vector2 _homePosition;
	private Vector2I _direction;
	private int _timer;
	private State _state = State.Watch;

	private enum State
	{
		Watch,
		Charge,
		Wait,
		Return
	}

	public BladeTrap()
	{
		ContactDamage = 2;
	}

	public override void _Ready()
	{
		base._Ready();
		IgnoresSword = true;
		_homePosition = GlobalPosition;
	}

	protected override void Think()
	{
		if (_timer > 0)
			_timer--;

		switch (_state)
		{
			case State.Watch:
				Watch();
				break;
			case State.Charge:
				Charge();
				break;
			case State.Wait:
				if (_timer == 0)
					_state = State.Return;
				break;
			case State.Return:
				Return();
				break;
		}
	}

	private void Watch()
	{
		if (_timer > 0 || Player == null)
			return;

		int dx = Mathf.RoundToInt(Player.GlobalPosition.X - GlobalPosition.X);
		int dy = Mathf.RoundToInt(Player.GlobalPosition.Y - GlobalPosition.Y);

		int chargeTicks;
		if (dy >= -SightRange && dy < SightRange)
		{
			_direction = dx < 0 ? Vector2I.Left : Vector2I.Right;
			chargeTicks = HorizontalChargeTicks;
		}
		else if (dx >= -SightRange && dx < SightRange)
		{
			_direction = dy < 0 ? Vector2I.Up : Vector2I.Down;
			chargeTicks = VerticalChargeTicks;
		}
		else
		{
			return;
		}

		if (WallAt(_direction, BigReach))
			return;

		_timer = chargeTicks;
		_state = State.Charge;
		Sfx.Play(LaunchSound);
	}

	private void Charge()
	{
		Slide(_direction * ChargeSpeed);

		if (_timer == 0 || WallAt(_direction, BigReach))
		{
			_timer = WaitTicks;
			_state = State.Wait;
			Sfx.Play(StopSound);
		}
	}

	private void Return()
	{
		Slide(-_direction * ReturnSpeed);

		if (GlobalPosition.Round() == _homePosition)
		{
			SnapTo(_homePosition);
			_timer = WaitTicks;
			_state = State.Watch;
		}
	}
}
