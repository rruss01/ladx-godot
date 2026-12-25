using Godot;

public partial class TeleportPad : Node2D
{
	private static readonly Vector2[] Orbit =
	{
		new(0, -8), new(6, -6), new(8, 0), new(6, 6),
		new(0, 8), new(-6, 6), new(-8, 0), new(-6, -6),
	};

	[Export] public AnimatedSprite2D Pad { get; set; }
	
	[Export] public Texture2D SparkleTexture { get; set; }

	public override void _PhysicsProcess(double delta)
	{
		int step = (int)(Engine.GetPhysicsFrames() >> 3);
		if (Pad != null)
			Pad.Frame = step & 1;
		QueueRedraw();
	}
	
	public override void _Draw()
	{
		if (SparkleTexture == null)
			return;
		int step = (int)(Engine.GetPhysicsFrames() >> 3);
		Vector2 half = SparkleTexture.GetSize() / 2;
		for (int i = 0; i < 4; i++)
			DrawTexture(SparkleTexture, Orbit[(step + i * 2) & 7] - half);
	}
}
