using Godot;

// A door, staircase or cave mouth. An Area2D with a CollisionShape2D, placed in a map scene.
// Its collision MASK must include the layer the player is on.
public partial class WarpTrigger : Area2D
{
	// Path of the map scene to go to. Leave empty to warp within the current map (stairs).
	[Export(PropertyHint.File, "*.tscn")] public string DestinationMap { get; set; } = "";

	// Which room of that map, and where on its screen (pixels from the top-left).
	// Don't land on top of another trigger: put the arrival point just in front of it.
	[Export] public Vector2I DestinationRoom { get; set; } = Vector2I.Zero;
	[Export] public Vector2I DestinationScreenPosition { get; set; } = new Vector2I(80, 64);

	[Export] public AudioStream Sound { get; set; }
	[Export] public bool Silent { get; set; } = false;
	[Export] public bool Teleport { get; set; } = false;

	public bool PlayerInside { get; private set; }

	private Player _player;
	private int _age;
	private bool _fired;   // so a trigger can only fire once per visit
	
	public override void _Ready()
	{
		Visible = false;
		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;
	}
	
	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player player)
			return;
	
		PlayerInside = true;
		_player = player;
		if (_age < 2)
			_fired = true;
		TryFire();   // fires right away if he walked in; waits if he arrived in the air
	}
	
	private void OnBodyExited(Node2D body)
	{
		if (body is not Player)
			return;
	
		PlayerInside = false;
		_player = null;
		_fired = false;   // re-arm for the next time he walks in
	}
	
	// BodyEntered only fires once, so if Link arrived in the air we have to keep asking until he lands.
	public override void _PhysicsProcess(double delta)
	{
		_age++;
		TryFire();
	}
	
	private void TryFire()
	{
		if (!PlayerInside || _fired || _player == null || _player.InAir)
			return;

		if (Teleport)
		{
		    Vector2 offset = _player.GlobalPosition - GlobalPosition;
		    if (Mathf.Abs(offset.X) > 3 || Mathf.Abs(offset.Y) > 3)
		        return;
		    _fired = true;
		    _player.StartTeleport(GlobalPosition, DestinationMap, DestinationRoom, DestinationScreenPosition);
		    return;
		}
	
		_fired = true;
		MapManager.Instance.GoTo(DestinationMap, DestinationRoom, DestinationScreenPosition, Sound, Silent);
	}
}
