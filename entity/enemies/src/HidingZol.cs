using Godot;

public partial class HidingZol : Enemy
{
	[Export] public AudioStream JumpSound { get; set; }

	private enum ZolState { Hidden, Emerging, PoppingUp, Wobble, Wait, Hop, Sink }

	private const int Gravity = 2;
	private const int WakeRange = 32;
	private const int EmergeTicks = 32;
	private const int PopHeight = 8 * 16;
	private const int PopVelocity = 8;
	private const int WobbleTicks = 32;
	private const int WobbleSpeed = 8;
	private const int WaitTicks = 16;
	private const int HopSpeed = 12;
	private const int HopVelocity = 24;
	private const int LandedWaitTicks = 32;
	private const int SinkTicks = 48;
	private const int HiddenTicks = 80;

	private const int SmallBlob = 1;
	private const int BigBlob = 2;
	private const int Standing = 3;

	private ZolState _state = ZolState.Hidden;
	private int _timer;
	private int _hopsLeft;

	public HidingZol()
	{
		MaxHealth = 1;
		ContactDamage = 1;
	}

	public override void _Ready()
	{
		base._Ready();
		SetHidden(true);
	}

	protected override void Think()
	{
		if (IsRecoiling)
			return;

		if (_timer > 0)
			_timer--;

		bool landed = ApplyGravity(Gravity);

		switch (_state)
		{
			case ZolState.Hidden:
				if (_timer == 0 && LinkInRange())
				{
					_hopsLeft = 3 + Random(3);
					_timer = EmergeTicks;
					_state = ZolState.Emerging;
				}
				break;

			case ZolState.Emerging:
				if (_timer > 0)
				{
					ShowVariant(_timer >= 16 ? SmallBlob : BigBlob);
					break;
				}
				Z = PopHeight;
				VZ = PopVelocity;
				ShowVariant(Standing);
				Sfx.Play(JumpSound);
				_state = ZolState.PoppingUp;
				break;

			case ZolState.PoppingUp:
				if (landed)
				{
					_timer = WobbleTicks;
					_state = ZolState.Wobble;
				}
				break;

			case ZolState.Wobble:
				if (_timer > 0)
				{
					Slide(new Vector2I((_timer & 4) != 0 ? -WobbleSpeed : WobbleSpeed, 0));
					break;
				}
				_timer = WaitTicks;
				Speed = Vector2I.Zero;
				SetHidden(false);
				_state = ZolState.Wait;
				break;

			case ZolState.Wait:
				Move(Speed);
				ShowVariant(Standing);
				if (_timer > 0)
					break;
				Speed = VectorToPlayer(HopSpeed);
				VZ = HopVelocity;
				Sfx.Play(JumpSound);
				_state = ZolState.Hop;
				break;

			case ZolState.Hop:
				Move(Speed);
				ShowVariant(BigBlob);
				if (!landed)
					break;
				Speed = Vector2I.Zero;
				_timer = LandedWaitTicks;
				_state = ZolState.Wait;
				if (--_hopsLeft == 0)
				{
					_timer = SinkTicks;
					Intangible = true;
					_state = ZolState.Sink;
				}
				break;

			case ZolState.Sink:
				if (_timer > 0)
				{
					ShowVariant(_timer >= 32 ? Standing : _timer < 16 ? SmallBlob : BigBlob);
					break;
				}
				_timer = HiddenTicks;
				SetHidden(true);
				_state = ZolState.Hidden;
				break;
		}
	}

	private bool LinkInRange()
	{
		Vector2 d = Player.GlobalPosition - GlobalPosition;
		return d.X >= -WakeRange && d.X < WakeRange && d.Y >= -WakeRange && d.Y < WakeRange;
	}

	private void SetHidden(bool hidden)
	{
		Intangible = hidden;
		if (Sprite != null)
			Sprite.Visible = !hidden;
	}

	private void ShowVariant(int variant)
	{
		if (Sprite == null)
			return;
		Sprite.Visible = true;
		Sprite.Frame = variant - 1;
	}
}
