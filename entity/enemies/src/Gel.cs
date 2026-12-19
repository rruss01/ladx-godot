using Godot;

public partial class Gel : Slime
{
	private const int ClingTicks = 128;
	private const int MashExtraTicks = 3;
	private const int NoTouchTicks = 48;
	private const int JumpOffSpeed = 16;
	private const int JumpOffVelocity = 32;

	private int _noTouchTicks;

	public Gel()
	{
		MaxHealth = 1;
		ContactDamage = 1;
		HitboxHalf = new Vector2I(2, 2);
	}

	protected override void Think()
	{
		if (_noTouchTicks > 0)
			_noTouchTicks--;

		base.Think();

		Intangible = State == SlimeState.Cling || _noTouchTicks > 0;
	}

	protected override void OnTouchPlayer()
	{
		if (State == SlimeState.Cling || _noTouchTicks > 0)
			return;

		Timer = ClingTicks;
		Speed = Vector2I.Zero;
		State = SlimeState.Cling;
	}

	protected override void RunState(bool landed)
	{
		if (State != SlimeState.Cling)
		{
			base.RunState(landed);
			return;
		}

		if (Timer > 0)
		{
			Vector2 wobble = new(((Timer >> 1) & 7) - 4, ((Timer >> 2) & 7) - 4);
			SnapTo(Player.GlobalPosition - wobble);
			Z = Mathf.RoundToInt(Player.Height * 16);
			VZ = 0;
			Player.GrabbedByGel();

			if (AnyInputHeld())
				Timer = Mathf.Max(0, Timer - MashExtraTicks);
			return;
		}

		_noTouchTicks = NoTouchTicks;
		Speed = VectorToPlayer(JumpOffSpeed);
		VZ = JumpOffVelocity;
		Z += 1;
		State = SlimeState.Leap;
	}

	private static bool AnyInputHeld() =>
		Input.IsActionPressed("ui_left") || Input.IsActionPressed("ui_right")
		|| Input.IsActionPressed("ui_up") || Input.IsActionPressed("ui_down")
		|| Input.IsActionPressed("button_a") || Input.IsActionPressed("button_b");

	protected override void ShowVariant(int variant)
	{
		if (Sprite != null)
			Sprite.FlipH = variant == 1;
	}
}
