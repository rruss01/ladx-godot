using Godot;

public partial class GroundShadow : Node2D
{
	private static readonly string[] Rows = [".######.", "########", ".######."];

	public static GroundShadow AttachTo(Node2D owner, float footY = 8)
	{
		GroundShadow shadow = new() { Position = new Vector2(0, footY - Rows.Length / 2f), Visible = false };
		owner.AddChild(shadow);
		owner.MoveChild(shadow, 0);
		return shadow;
	}

	public override void _Draw()
	{
		Vector2 topLeft = new(-Rows[0].Length / 2f, -Rows.Length / 2f);
		for (int y = 0; y < Rows.Length; y++)
			for (int x = 0; x < Rows[y].Length; x++)
				if (Rows[y][x] == '#')
					DrawRect(new Rect2(topLeft + new Vector2(x, y), Vector2.One), Colors.Black);
	}
}
