using Godot;

public static class PlayerTables
{
	// Directions are indexed like SwordHitbox.DirectionIndex: 0 right, 1 left, 2 up, 3 down.

	// --- Body ---
	public static readonly Vector2 BodyCenter = new(0, 3);
	public static readonly Vector2 BodyHalf = new(4, 5);

	// --- Wall sliding ---
	public static readonly Vector2[][] NudgePoints =
	[
		[new(4.5f, 1.5f),   new(4.5f, 4.5f)],
		[new(-4.5f, 1.5f),  new(-4.5f, 4.5f)],
		[new(-1.5f, -2.5f), new(1.5f, -2.5f)],
		[new(-1.5f, 8.5f),  new(1.5f, 8.5f)],
	];

	public static readonly Vector2[][] CornerPoints =
	[
		[new(4.5f, -1.5f),  new(4.5f, 7.5f)],
		[new(-4.5f, -1.5f), new(-4.5f, 7.5f)],
		[new(-3.5f, -2.5f), new(3.5f, -2.5f)],
		[new(-3.5f, 8.5f),  new(3.5f, 8.5f)],
	];

	// --- Ledges ---
	public static readonly Vector2[] LedgeProbes = [new(-3.5f, 8.5f), new(3.5f, 8.5f)];

	// --- Sword ---
	public static readonly int[] SwordSwingSteps = [3, 3, 8]; // draw, swing start, swing middle
	public const int SwordSwingFrames = 14; // sum of SwordSwingSteps
	public static readonly Vector2[] ClinkOffsets = [new(10, -4), new(-26, -4), new(-12, -26), new(-4, 10)];

	// --- Shadow ---
	public static readonly string[] ShadowRows = [".######.", "########", ".######."];
}
