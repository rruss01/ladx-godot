using Godot;

public partial class StalfosEvasive : Enemy
{
	[Export] public AudioStream JumpSound { get; set; }

	private static readonly int[] WanderSpeeds = { 0, 6, -6, -6, 6 };

	private const int DodgeRange = 36;
	private const int DodgeTicks = 8;
	private const int DodgeSpeed = 18;
	private const int DodgeVelocity = 21;
	private const int Gravity = 1;
	private const int LandingSpeed = 8;

	private bool _inAir;
	private bool _pickDirection = true;
	private int _dodgeTicks;
	
	protected override float FootY => 6;

	public StalfosEvasive()
	{
		MaxHealth = 2;
		ContactDamage = 1;
	}

	protected override void Think()
	{
		if (_dodgeTicks > 0)
			_dodgeTicks--;
		Intangible = _dodgeTicks > 0;

		if (IsRecoiling)
			return;

		if (_inAir)
			UpdateAir();
		else
			UpdateGround();
	}

	private void UpdateGround()
	{
		bool hitX = Move(new Vector2I(Speed.X, 0));
		bool hitY = Move(new Vector2I(0, Speed.Y));

		if (ShouldDodge())
		{
			StartDodge();
			return;
		}

		if (hitX)
			Speed = new Vector2I(Flip(Speed.X), Speed.Y);
		else if (hitY)
			Speed = new Vector2I(Speed.X, Flip(Speed.Y));

		if (_pickDirection || Random(0x2F) == 0)
			PickDirection();
		_pickDirection = false;

		ShowVariant((int)((Engine.GetPhysicsFrames() >> 3) & 1));
	}

	private bool ShouldDodge()
	{
		if (!Input.IsActionPressed("button_a") && !Input.IsActionPressed("button_b"))
			return false;

		Vector2 d = Player.GlobalPosition - GlobalPosition;
		return d.X >= -DodgeRange && d.X < DodgeRange && d.Y >= -DodgeRange && d.Y < DodgeRange;
	}

	private void StartDodge()
	{
		_dodgeTicks = DodgeTicks;
		Intangible = true;
		_inAir = true;
		VZ = DodgeVelocity;
		Speed = -VectorToPlayer(DodgeSpeed);
		Sfx.Play(JumpSound);
		ShowVariant(2);
	}

	private void UpdateAir()
	{
		Move(Speed);
		if (!ApplyGravity(Gravity))
			return;

		Speed = new Vector2I(LandingSpeed, LandingSpeed);
		_inAir = false;
	}

	private void PickDirection()
	{
		int x = WanderSpeeds[Random(3)];
		int y = x == 0 ? WanderSpeeds[3 + Random(1)] : 0;
		Speed = new Vector2I(x, y);
	}

	private static int Flip(int speed) => (sbyte)((byte)speed ^ 0xF0);

	private void ShowVariant(int variant)
	{
		if (Sprite == null)
			return;
		Sprite.Frame = variant == 2 ? 1 : 0;
		Sprite.FlipH = variant == 1;
	}
}
