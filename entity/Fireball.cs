using Godot;

public partial class Fireball : Enemy
{
	public override bool CountsForRoomClear => false;
	private const int DissolveTicks = 16;

	private int _dissolveTicks;

	public Fireball()
	{
		ContactDamage = 1;
		HitboxHalf = new Vector2I(2, 2);
	}

	public void Aim(Vector2I speed) => Speed = speed;

	protected override int DamageFrom(Weapon weapon) => 0;

	protected override void OnHarmlessHit(Vector2 source) => StartDissolve();

	protected override void OnShieldBash() => StartDissolve();

	private void StartDissolve()
	{
		if (_dissolveTicks > 0)
			return;
		_dissolveTicks = DissolveTicks;
		Intangible = true;
	}

	protected override void Think()
	{
		if (_dissolveTicks > 0)
		{
			_dissolveTicks--;
			ShowFrame(2 + (int)((_dissolveTicks >> 3) & 1));
			if (_dissolveTicks == 0)
				QueueFree();
			return;
		}

		ShowFrame((int)((Engine.GetPhysicsFrames() >> 3) & 1));
		Slide(Speed);

		if (!RoomRect.HasPoint(GlobalPosition))
			QueueFree();
	}

	private void ShowFrame(int frame)
	{
		if (Sprite != null)
			Sprite.Frame = frame;
	}
}
