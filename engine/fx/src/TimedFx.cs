using Godot;

public partial class TimedFx : Node2D
{
	[Export] public Texture2D Sheet { get; set; }
	[Export] public int[] FrameTicks { get; set; } = [7, 8];
	[Export] public Vector2 SheetOffset { get; set; }

	private Sprite2D _sprite;
	private int _tick, _frame, _frameEnd;

	public override void _Ready()
	{
		_sprite = new Sprite2D
		{
			Texture = Sheet,
			Hframes = FrameTicks.Length,
			Centered = false,
			Position = SheetOffset,
		};
		AddChild(_sprite);
		_frameEnd = FrameTicks[0];
	}

	public override void _PhysicsProcess(double delta)
	{
		_tick++;
		if (_tick < _frameEnd) return;

		_frame++;
		if (_frame >= FrameTicks.Length)
		{
			QueueFree();
			return;
		}
		_frameEnd += FrameTicks[_frame];
		_sprite.Frame = _frame;
	}
}
