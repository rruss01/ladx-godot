using Godot;

public partial class Octorok : RoamingEnemy
{
	public Octorok()
	{
		MaxHealth = 1;
		ContactDamage = 1;
	}

	// The original stores only two sets of art and flips them (OctorokSpriteVariants):
	// up is "down" flipped vertically, right is "side" flipped horizontally.
	protected override void ShowPose(int frame)
	{
		if (Sprite == null)
			return;

		Sprite.Animation = Facing.Y != 0 ? "down" : "side";
		Sprite.Frame = frame;
		Sprite.FlipV = Facing == Vector2I.Up;
		Sprite.FlipH = Facing == Vector2I.Right;
	}

	protected override void Fire()
	{
		// Next step: the rock (ENTITY_OCTOROK_ROCK, SpawnOctorokRock in 03_moblin.asm).
		// It starts 8 px ahead of the Octorok, flies at $20 (2 px per tick), and Link's
		// shield blocks it. Build it on your Projectile class with Affiliation = Enemy.
	}
}
