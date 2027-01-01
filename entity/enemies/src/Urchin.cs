using Godot;

public partial class Urchin : Enemy
{
	private const int PushSpeed = 3;
	private const int SpinStepFrames = 16;
	private const int TouchDamage = 1;

	[Export] public AudioStream PushSound { get; set; }

	private AudioStreamPlayer _pushSfx;

	public override bool CountsForRoomClear => false;

	public Urchin()
	{
		MaxHealth = 1;
		ContactDamage = 0;
	}

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer |= PhysicsLayers.World;
	}

	protected override void Think()
	{
		int step = (int)(Engine.GetPhysicsFrames() / SpinStepFrames) & 3;
		Sprite.FlipH = step is 1 or 2;
		Sprite.FlipV = step is 2 or 3;

		if (IsRecoiling || !TouchingPlayer())
			return;

		Vector2I toPlayer = DirectionToPlayer();
		if (Player.Blocks(toPlayer))
		{
			Move(-toPlayer * PushSpeed);
			if (!IsInstanceValid(_pushSfx) || !_pushSfx.Playing)
				_pushSfx = Sfx.Play(PushSound);
		}
		else if (!Player.InAir)
		{
			Player.Hurt(TouchDamage, GlobalPosition);
		}
	}

	private bool TouchingPlayer()
	{
		Rect2 me = new(GlobalPosition - new Vector2(8, 8), new Vector2(16, 16));
		return me.Intersects(Player.BodyRect().Grow(1));
	}
}
