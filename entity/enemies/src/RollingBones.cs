using Godot;

public partial class RollingBones : Enemy
{
	[Export] public AudioStream BounceSound { get; set; }
	[Export] public AudioStream PoofSound { get; set; }
	public override MusicTrack BossMusic => MusicTrack.MiniBossBattle;

	private enum BonesState { Approach, WindUp, Kicked, Hop }

	private const int Gravity = 2;
	private const int WalkSpeed = 8;
	private const int WalkHopVelocity = 12;
	private const int KickRange = 16;
	private const int WindUpTicks = 24;
	private const int KickSpeed = 16;
	private const int AfterKickTicks = 32;
	private const int LandPauseTicks = 16;
	private const int HopSpeed = 16;
	private const int HopVelocity = 25;
	private const int AngryHopSpeed = 20;
	private const int AngryHopVelocity = 22;
	private const int AngryBelowHealth = 5;
	private const int BackToBarTicks = 8;
	private const int LoudLandingBelow = -14;
	private const int DeathTicks = 255;
	private const int DeathPuffsBelow = 128;

	private BonesState _state = BonesState.Approach;
	private int _timer;
	private bool _facingRight;
	private int _deathTicks;
	private RollingBonesBar _bar;

	protected override float FootY => 12;
	public bool IsDefeated => _deathTicks > 0;

	public RollingBones()
	{
		MaxHealth = 8;
		ContactDamage = 2;
	}

	protected override void Die()
	{
		_deathTicks = DeathTicks;
		Intangible = true;
		Speed = Vector2I.Zero;
		Sfx.Play(DeathSound);
	}

	protected override void Think()
	{
		if (_deathTicks > 0)
		{
			UpdateDeath();
			return;
		}

		if (_timer > 0)
			_timer--;

		if (IsRecoiling)
			return;

		if (Speed.X != 0)
			_facingRight = Speed.X > 0;
		if (Sprite != null)
			Sprite.FlipH = !_facingRight;

		int vzBefore = VZ - Gravity;
		bool landed = ApplyGravity(Gravity);
		if (landed && vzBefore < LoudLandingBelow)
			Sfx.Play(BounceSound);

		_bar ??= FindBar();

		switch (_state)
		{
			case BonesState.Approach: UpdateApproach(landed); break;
			case BonesState.WindUp: UpdateWindUp(); break;
			case BonesState.Kicked:
				if (_timer == 0)
					_state = BonesState.Hop;
				break;
			case BonesState.Hop: UpdateHop(landed); break;
		}
	}

	private RollingBonesBar FindBar()
	{
		foreach (Enemy e in RoomMates())
			if (e is RollingBonesBar bar)
				return bar;
		return null;
	}

	private void UpdateApproach(bool landed)
	{
		if (_timer > 0 || _bar == null)
			return;

		float dx = GlobalPosition.X - _bar.GlobalPosition.X;
		Speed = new Vector2I(dx < 0 ? WalkSpeed : -WalkSpeed, 0);

		if (dx >= -KickRange && dx < KickRange)
		{
			_timer = WindUpTicks;
			_state = BonesState.WindUp;
			return;
		}

		Slide(Speed);
		if (landed || Z == 0)
			VZ = WalkHopVelocity;
		ShowFrame(1);
	}

	private void UpdateWindUp()
	{
		if (_timer > 0)
			return;

		_bar?.Kick(_facingRight ? KickSpeed : -KickSpeed);
		_timer = AfterKickTicks;
		_state = BonesState.Kicked;
		ShowFrame(0);
	}

	private void UpdateHop(bool landed)
	{
		ShowFrame(Z < 8 * 16 ? 1 : 2);

		if (_timer == 1)
		{
			bool angry = Health < AngryBelowHealth;
			int speed = angry ? AngryHopSpeed : HopSpeed;
			VZ = angry ? AngryHopVelocity : HopVelocity;

			float roomMiddle = RoomRect.Position.Y + RoomRect.Size.Y / 2;
			int speedY = GlobalPosition.Y < roomMiddle ? speed : -speed;
			Speed = new Vector2I(_facingRight ? speed : -speed, speedY);
		}

		if (_timer != 0)
			return;

		if (landed || (Z == 0 && VZ <= 0))
		{
			_timer = LandPauseTicks;
			return;
		}

		bool hitX = Move(new Vector2I(Speed.X, 0));
		Move(new Vector2I(0, Speed.Y));
		if (!hitX)
			return;

		_state = BonesState.Approach;
		_timer = BackToBarTicks;
		Speed = Vector2I.Zero;
	}

	private void UpdateDeath()
	{
		_deathTicks--;
		ShowHurtPalette((_deathTicks & 4) != 0);

		if (_deathTicks < DeathPuffsBelow && (_deathTicks & 7) == 0) 
		{
			Poof(GlobalPosition + new Vector2(Random(15) - 8, Random(15) - 8));
			Sfx.Play(PoofSound);
		}

		if (_deathTicks > 0)
			return;

		EmitSignal(SignalName.Killed);
		QueueFree();
	}

	private void ShowFrame(int frame)
	{
		if (Sprite != null)
			Sprite.Frame = frame;
	}
}
