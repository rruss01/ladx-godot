using Godot;

public abstract partial class Slime : Enemy
{
	protected enum SlimeState { Pause, Inch, Prepare, Leap, Cling }

	private const int Gravity = 3;
	private const int InchSpeed = 4;
	private const int InchTicks = 7;
	private const int PauseTicks = 16;
	private const int PrepareTicks = 80;
	private const int ShakeSpeed = 8;
	private const int LeapSpeed = 16;
	private const int LeapVelocity = 32;
	private const int FrameHoldTicks = 8;

	protected SlimeState State = SlimeState.Pause;
	protected int Timer;
	private int _frameHold;

	protected override void Think()
	{
		if (Timer > 0)
			Timer--;

		bool landed = ApplyGravity(3);
		AfterGravity();

		if (IsRecoiling || IsDying || IsQueuedForDeletion())
			return;

		Animate();
		RunState(landed);
	}

	protected virtual void AfterGravity() {}


	protected virtual void RunState(bool landed)
	{
		switch (State)
		{
			case SlimeState.Pause:
				Move(Speed);
				if (Timer > 0)
					return;
				Timer = InchTicks;
				Speed = VectorToPlayer(InchSpeed);
				State = SlimeState.Inch;
				break;

			case SlimeState.Inch:
				if (Timer > 0)
				{
					Move(Speed);
					return;
				}
				Timer = PauseTicks;
				Speed = Vector2I.Zero;
				if (Random(15) == 0)
				{
					Timer = PrepareTicks;
					State = SlimeState.Prepare;
				}
				else
				{
					State = SlimeState.Pause;
				}
				break;

			case SlimeState.Prepare:
				if (Timer > 0)
				{
					Speed = new Vector2I((Timer & 4) != 0 ? -ShakeSpeed : ShakeSpeed, 0);
					Move(Speed);
					return;
				}
				Speed = VectorToPlayer(LeapSpeed);
				VZ = LeapVelocity;
				State = SlimeState.Leap;
				break;

			case SlimeState.Leap:
				Move(Speed);
				if (landed)
					State = SlimeState.Pause;
				break;
		}
	}

	private void Animate()
	{
		if (_frameHold > 0)
		{
			_frameHold--;
			return;
		}

		int variant = (int)State & 1;
		if (variant == 1)
			_frameHold = FrameHoldTicks;
		ShowVariant(variant);
	}

	protected abstract void ShowVariant(int variant);

	public void Launch(int z, int vz)
	{
		Z = z;
		VZ = vz;
		Speed = Vector2I.Zero;
		State = SlimeState.Pause;
		Timer = 0;
	}
}
