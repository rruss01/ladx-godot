using Godot;

public enum DropKind { Heart, Rupee }

public partial class Droppable : Area2D
{
	[Export] public DropKind Kind { get; set; } = DropKind.Heart;
	[Export] public int Amount { get; set; } = 2;
	[Export] public AudioStream PickupSound { get; set; }
	[Export] public bool SwordCanCollect { get; set; } = true;

	// --- The original's timings (60 fps) ---
	private const int HopSpeed = 16;          // $10: starting upward speed, 1/16 px per tick
	private const int GravitySpeed = 2;       // speed drops by 2 every tick
	private const int MinBounceSpeed = 7;     // a bounce slower than this and it just rests
	private const int PickupDelayTicks = 24;  // $18: can't be grabbed right away
	private const int LifetimeSteps = 128;    // $80: counts down once every 4 ticks (about 8.5 s)
	private const int BlinkBelowStep = 28;    // $1C: blinks for the last 28 steps (about 1.9 s)

	private Node2D _sprite, _carrier;
	private Player _player;
	private CollisionShape2D _shape;
	private int _age, _z16;
	private int _speedZ = HopSpeed;
	private bool _resting;
	private GroundShadow _shadow;

	public override void _Ready()
	{
		AddToGroup("droppable"); // cleared by ItemDrops on scroll
		CollisionLayer = 0;
		CollisionMask = PhysicsLayers.Player;
		_sprite = GetNodeOrNull<Node2D>("Sprite");
		_shape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		_player = GetTree().GetFirstNodeInGroup("player") as Player;
		_shadow = GroundShadow.AttachTo(this, Kind == DropKind.Heart ? 4 : 8);
	}

	public override void _PhysicsProcess(double delta)
	{
		_age++;

		if (_carrier == null) UpdateHop();

		_shadow.Visible = _z16 > 0 && _carrier == null && _player?.IsSideView != true;

		UpdateLifetime();
		if (IsQueuedForDeletion()) return;

		if (_carrier != null) { UpdateCarried(); return; }

		if (_age >= PickupDelayTicks)
			TryCollect();
	}

	public Rect2 HitRect()
	{
		Vector2 size = _shape?.Shape is RectangleShape2D r ? r.Size : new Vector2(8, 8);
		Vector2 center = (_shape?.GlobalPosition ?? GlobalPosition) + new Vector2(0, -(_z16 >> 4));
		return new Rect2(center - size / 2f, size);
	}

	public bool TryGrab(Node2D carrier, Rect2 carrierRect) {
		if (_carrier != null || !HitRect().Intersects(carrierRect)) return false;
		_carrier = carrier;
		return true;
	}

	private void UpdateCarried()
	{
		// Boomerang gone = caught (or the room changed): this is where we get collected.
		if (!IsInstanceValid(_carrier) || _carrier.IsQueuedForDeletion())
		{
			Collect();
			return;
		}
	
		GlobalPosition = _carrier.GlobalPosition;   // ride at its center
		_z16 = 0;
		if (_sprite != null)
			_sprite.Position = Vector2.Zero;
	}
	
	// Same order as the original: add speed to height, then apply gravity, then check the ground.
	private void UpdateHop()
	{
		if (_resting)
			return;

		_z16 += _speedZ;
		_speedZ -= GravitySpeed;

		if (_z16 < 0)
		{
			_z16 = 0;

			// Bounce at half the landing speed
			int bounce = ~(_speedZ >> 1);
			if (bounce >= MinBounceSpeed)
			{
				_speedZ = bounce;
			}
			else
			{
				_speedZ = 0;
				_resting = true;
			}
		}

		if (_sprite != null)
			_sprite.Position = new Vector2(0, -(_z16 >> 4));
	}

	private void UpdateLifetime()
	{
		int step = LifetimeSteps - _age / 4;

		if (step <= 0)
		{
			QueueFree();
			return;
		}

		// Over the last stretch it flickers: hidden on even steps, shown on odd ones.
		if (_sprite != null)
			_sprite.Visible = step >= BlinkBelowStep || (step & 1) == 1;
	}

	// Polls instead of using BodyEntered, because Link may already be standing on it
	// when the pickup delay ends.
	private void TryCollect()
	{
		foreach (Node2D body in GetOverlappingBodies())
			if (body is Player) { Collect(); return; }
		
		if (SwordCanCollect && IsInstanceValid(_player)
			&& _player.TryGetSwordHitbox(out Rect2 box) 
			&& box.Intersects(HitRect()))
			Collect();
	}

	private void Collect()
	{
		switch (Kind)
		{
			case DropKind.Heart:
				Inventory.Instance.AddHealth(Amount);
				break;
			case DropKind.Rupee:
				Inventory.Instance.AddRupees(Amount);
				break;
		}

		PlayPickupSound();
		QueueFree();
	}

	private void PlayPickupSound() => Sfx.Play(PickupSound);
}
