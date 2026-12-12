using Godot;

public partial class HardhatBeetle : Enemy
{
	private const int MinChaseSpeed = 4;
	private const int ChaseSpeedRange = 7;

	public HardhatBeetle()
	{
		MaxHealth = 4;
		ContactDamage = 2;
	}

	protected override int DamageFrom(Weapon weapon) => 0;

	protected override void Think()
	{
		if (IsRecoiling)
			return;

		bool hitX = Move(new Vector2I(Speed.X, 0));
		bool hitY = Move(new Vector2I(0, Speed.Y));

		if (Sprite != null)
			Sprite.Frame = (int)((Engine.GetPhysicsFrames() >> 3) & 1);

		if (((Engine.GetPhysicsFrames() ^ GetInstanceId()) & 3) != 0)
			return;

		Vector2I target = VectorToPlayer(MinChaseSpeed + Random(ChaseSpeedRange));

		int speedY = StepToward(Speed.Y, target.Y);
		if (hitY)
			speedY = 0;

		int speedX = StepToward(Speed.X, target.X);
		if (hitX)
			speedX = 0;

		Speed = new Vector2I(speedX, speedY);
	}

	private static int StepToward(int current, int target) =>
		current + Mathf.Sign(target - current);
}
