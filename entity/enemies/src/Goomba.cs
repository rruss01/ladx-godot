using Godot;

public partial class Goomba : Enemy
{
	private const int WalkSpeed = 8;
	private const int Gravity = 2;
	private const int SquashTicks = 48;

	[Export] public AudioStream StompSound { get; set; }

	private bool _started;
	private bool _squashed;
	private int _squashTicks;

	protected override void Think()
	{
		if (_squashed)
		{
			if (--_squashTicks <= 0)
				Die();
			return;
		}

		if (!_started)
		{
			_started = true;
			Speed = new Vector2I(Player.GlobalPosition.X < GlobalPosition.X ? -WalkSpeed : WalkSpeed, 0);
		}

		Speed = new Vector2I(Speed.X, Speed.Y + Gravity);
		if (Move(new Vector2I(Speed.X, 0)))
			Speed = new Vector2I(-Speed.X, Speed.Y);
		if (Move(new Vector2I(0, Speed.Y)))
			Speed = new Vector2I(Speed.X, 0);

		Sprite.Animation = "walk";
		Sprite.Frame = 0;
		Sprite.FlipH = (Engine.GetPhysicsFrames() & 16) != 0;
	}

	protected override void OnTouchPlayer()
	{
		if (!Player.IsStomping)
		{
			base.OnTouchPlayer();
			return;
		}

		_squashed = true;
		_squashTicks = SquashTicks;
		Intangible = true;
		Speed = Vector2I.Zero;
		Sprite.Play("squashed");
		Sprite.FlipH = false;
		Sfx.Play(StompSound);
		Player.BounceOffEnemy();
	}

	protected override void DropLoot()
	{
		if (_squashed)
			InteractiveTiles.Instance?.RequestSpawn("heart", GlobalPosition);
		else
			base.DropLoot();
	}
}
