using Godot;

public partial class FloatingItem : Node2D
{
	private static readonly int[] Bob = { 15, 15, 16, 17, 17, 17, 16, 15 };
	private const int ReachHeight = 12;

	[Export] public Sprite2D Item { get; set; }
	[Export] public Sprite2D LeftWing { get; set; }
	[Export] public Sprite2D RightWing { get; set; }
	[Export] public Texture2D HeartTexture { get; set; }
	[Export] public Texture2D ArrowsTexture { get; set; }
	[Export] public AudioStream CollectSound { get; set; }

	private bool _hearts;
	private float _height = 19;

	public override void _Ready()
	{
		int column = Mathf.FloorToInt(GlobalPosition.X / 16) % 10;
		_hearts = column % 2 == 0;
		Item.Texture = _hearts ? HeartTexture : ArrowsTexture;
		GroundShadow.AttachTo(this).Visible = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		ulong frames = Engine.GetPhysicsFrames();
		_height = Bob[(frames >> 3) & 7];
		Vector2 lift = new(0, -_height);
		Item.Position = lift;
		LeftWing.Position = lift + new Vector2(-8, 0);
		RightWing.Position = lift + new Vector2(8, 0);
		bool flap = (frames & 8) != 0;
		LeftWing.FlipV = RightWing.FlipV = flap;

		if (GetTree().GetFirstNodeInGroup("player") is not Player player || player.Height < ReachHeight)
			return;
		Rect2 me = new(GlobalPosition + lift - new Vector2(8, 8), new Vector2(16, 16));
		Rect2 body = player.BodyRect();
		body.Position -= new Vector2(0, player.Height);
		if (!me.Intersects(body))
			return;

		if (_hearts) Inventory.Instance.AddHealth(6);
		else Inventory.Instance.AddAmmo(AmmoType.Arrows, 10);
		Sfx.Play(CollectSound);
		QueueFree();
	}
}
