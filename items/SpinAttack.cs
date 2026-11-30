using Godot;

// The spin attack's data, from these tables in LADX-Disassembly:
// (bank2.asm: LinkDirectionToAbsolute, LinkDirectionToSwordAnimationState, LinkDirectionToSwordDirection).

public static class SpinAttack
{
	// The original's sword directions, numbered clockwise starting from the right (SWORD_DIRECTION_*).
	public const int Right = 0;
	public const int RightBottom = 1;
	public const int Bottom = 2;
	public const int LeftBottom = 3;
	public const int Left = 4;
	public const int LeftTop = 5;
	public const int Top = 6;
	public const int RightTop = 7;

	// Where the sword points on each step. Row = which way Link was facing: R, L, U, D
	public static readonly int[][] SwordDirection =
	{
		new[] { 1, 2, 3, 4, 5, 6, 7, 0 }, // right (clockwise)
		new[] { 3, 2, 1, 0, 7, 6, 5, 4 }, // left  (counter-clockwise)
		new[] { 5, 4, 3, 2, 1, 0, 7, 6 }, // up    (counter-clockwise)
		new[] { 1, 0, 7, 6, 5, 4, 3, 2 } // down  (counter-clockwise)
	};

	// Which way Link's BODY faces on each step: 0 = right, 1 = left, 2 = up, 3 = down.
	// Each way is held for two steps, so the body turns a quarter turn every other step.
	public static readonly int[][] BodyDirection =
	{
		new[] { 0, 3, 3, 1, 1, 2, 2, 0 }, // right
		new[] { 1, 3, 3, 0, 0, 2, 2, 1 }, // left 
		new[] { 2, 1, 1, 3, 3, 0, 0, 2 }, // up   
		new[] { 3, 0, 0, 2, 2, 1, 1, 3 } // down 
	};

	// Frame numbers in the "spin-attack" body animation: down, right, up, left are frames 0, 1, 3, 5.
	private static readonly int[] BodyFrameFor = { 1, 5, 3, 0 };
	public static int BodyFrame(int bodyDirection) => BodyFrameFor[bodyDirection];

	// From LADX: UpdateSpinAttackAnimation.
	public const int StartCounter = 32; // $20

	// Where the sword looks for interactive tiles
	public static readonly Vector2[] TileProbe =
	{
		new Vector2(22, 8),   // right
		new Vector2(22, 22),  // down-right
		new Vector2(8, 22),   // down
		new Vector2(-6, 22),  // down-left
		new Vector2(-6, 8),   // left
		new Vector2(-6, -6),  // up-left
		new Vector2(8, -6),   // up
		new Vector2(22, -6)   // up-right
	};
}
