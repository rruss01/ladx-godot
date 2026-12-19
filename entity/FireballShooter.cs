using Godot;
using System.Linq;

public partial class FireballShooter : Enemy
{
	[Export] public PackedScene FireballScene { get; set; }

	public override bool CountsForRoomClear => false;

	private const int SafeRange = 32;
	private const int FireEveryTicks = 128;
	private const int FireballSpeed = 20;

	private int _counter;

	public FireballShooter()
	{
		ContactDamage = 0;
	}

	public override void _Ready()
	{
		base._Ready();
		Intangible = true;
		if (Sprite != null)
			Sprite.Visible = false;
	}

	protected override void Think()
	{
		if (PlayerTooClose())
			return;

		_counter++;
		if ((_counter & (FireEveryTicks - 1)) != 0)
			return;

		if (!RoomStillHasEnemies() || FireballScene == null)
			return;

		Fireball fireball = FireballScene.Instantiate<Fireball>();
		fireball.Position = GlobalPosition;
		fireball.Aim(VectorToPlayer(FireballSpeed));
		if (GetParent() is EntitySpawner spawner)
			spawner.Adopt(fireball, this);
		else
			GetParent().CallDeferred(Node.MethodName.AddChild, fireball);
	}

	private bool PlayerTooClose()
	{
		Vector2 d = Player.GlobalPosition - GlobalPosition;
		return d.X >= -SafeRange && d.X < SafeRange && d.Y >= -SafeRange && d.Y < SafeRange;
	}

	private bool RoomStillHasEnemies() =>
		RoomMates().Any(e => !e.IsIntangible && e is not (FireballShooter or Fireball or RollingBonesBar));
}
