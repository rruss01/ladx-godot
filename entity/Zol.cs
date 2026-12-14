using Godot;

public partial class Zol : Slime
{
	[Export] public PackedScene GelScene { get; set; }

	private const int SplitAtFlashTick = 8;
	private const int SplitHopVelocity = 32;
	private const int SplitOffset = 4;

	public Zol()
	{
		MaxHealth = 2;
		ContactDamage = 1;
	}

	protected override void AfterGravity()
	{
		if (FlashTicks == SplitAtFlashTick && !IsDying)
			Split();
	}

	private void Split()
	{
		SpawnGel(-SplitOffset);
		SpawnGel(SplitOffset);
		QueueFree();
	}

	private void SpawnGel(int offsetX)
	{
		if (GelScene == null)
			return;

		Gel gel = GelScene.Instantiate<Gel>();
		gel.Position = GlobalPosition + new Vector2(offsetX, 0);
		gel.Launch(Z, SplitHopVelocity);

		if (GetParent() is EntitySpawner spawner)
			spawner.Adopt(gel, this);
		else
			GetParent().CallDeferred(Node.MethodName.AddChild, gel);
	}

	protected override void ShowVariant(int variant)
	{
		if (Sprite != null)
			Sprite.Frame = variant;
	}
}
