using Godot;
using System.Linq;
using System.Collections.Generic;

// The base class every enemy inherits from.
public abstract partial class Enemy : CharacterBody2D
{

	public enum Weapon { Sword, SwordStrong }
	[Signal] public delegate void KilledEventHandler();
	[Export] public string DefeatedFlag { get; set; } = "";

	[ExportGroup("Stats")]
	[Export] public int MaxHealth { get; set; } = 1;
	[Export] public int ContactDamage { get; set; } = 1;
	[Export] public Vector2I HitboxHalf { get; set; } = new(5, 5);

	[ExportGroup("Sounds")]
	[Export] public AudioStream HitSound { get; set; }
	[Export] public AudioStream DeathSound { get; set; }
	[Export] public AudioStream FallSound { get; set; }

	[ExportGroup("Death")]
	// The original's death cloud: 4 poses, 8 ticks each. Until you've made that scene,
	// your Poof scene works as a stand-in.
	[Export] public PackedScene DeathCloud { get; set; }

	// ---- The original's shared timings (bank3.asm) ----
	private const int HitFlashTicks = 24;
	private const int RecoilTicks = 10;      	
	private const int RecoilSpeed = 48;      
	private const int DeathCloudTicks = 32;  
	private const int RoomEdgeMargin = 6;
	private const int FallTicks = 111;
	private static readonly int[] FallSpeeds = { 0, 1, 3, 6 };
	private static readonly float[] FallScales = { 0.5f, 0.5f, 0.75f, 1f };

	// 0 right, 1 left, 2 up, 3 down: the original's direction order, so tables port directly.
	protected static readonly Vector2I[] Directions =
		{ Vector2I.Right, Vector2I.Left, Vector2I.Up, Vector2I.Down };

	public int Health { get; protected set; }
	public Vector2I Facing { get; protected set; } = Vector2I.Down;
	public bool IsRecoiling => _recoilTicks > 0;
	public bool IsDying { get; private set; }

	public Rect2 Hitbox => new(
		GlobalPosition.X - HitboxHalf.X, GlobalPosition.Y - Height - HitboxHalf.Y, 
		HitboxHalf.X * 2, HitboxHalf.Y * 2);

	protected Player Player { get; private set; }
	protected AnimatedSprite2D Sprite { get; private set; }
	protected Vector2I Speed;

	private Vector2I _subpixel;
	private Vector2I _recoilVelocity;
	private int _flashTicks, _recoilTicks;
	private int _cloudTicks = -1;   // -1 = not in the death cloud yet
	public Vector2I HomeRoom { get; private set; }
	private Rect2 _roomRect;
	private bool _hasRoom;
	private GroundShadow _shadow;
	protected virtual float FootY => 8;
	private readonly List<CanvasItem> _sprites = new();

	protected abstract void Think();
	protected virtual int DamageFrom(Weapon weapon) => weapon == Weapon.SwordStrong ? 2 : 1;
	protected virtual void OnTouchPlayer() => Player.Hurt(ContactDamage, GlobalPosition);
	protected virtual void DropLoot() => InteractiveTiles.Instance?.RequestSpawn("hr", GlobalPosition);
	protected int Z, VZ;
	public float Height => Z / 16f;
	
	protected bool ApplyGravity(int gravity) {
		if (Z == 0 && VZ <= 0)
			return false;
		Z += VZ;
		VZ -= gravity;
		if (Z > 0) return false;
		Z = 0;
		VZ = 0;
		return true;
	}
	
	protected bool PlayerWithin(int px)
	{
		Vector2 d = (Player.GlobalPosition - GlobalPosition).Abs();
		return d.X < px && d.Y < px;
	}
	
	protected bool IgnoresSword { get; set; }
	protected bool Intangible { get; set; }
	protected int FlashTicks => _flashTicks;
	private ShaderMaterial _normalMaterial, _hurtMaterial;
	public bool IsFalling => _fallTicks > 0;
	private int _fallTicks;
	private Vector2 _fallTarget;
	
	protected virtual void OnShieldBash() => StartRecoil(Player.GlobalPosition);
	protected virtual void OnHarmlessHit(Vector2 source) => StartRecoil(source);
	
	protected IEnumerable<Enemy> RoomMates() =>
		GetTree().GetNodesInGroup("enemy").OfType<Enemy>()
			.Where(e => e != this && e.HomeRoom == HomeRoom && !e.IsDying);
	
	// ---- The shared machinery ----
	public override void _Ready()
	{
		AddToGroup("enemy");
		Killed += () => GameState.Instance?.Set(DefeatedFlag);
		Health = MaxHealth;
		Sprite = GetNodeOrNull<AnimatedSprite2D>("Sprite");
		if (Sprite != null && Sprite.Material == null)
			(_normalMaterial, _hurtMaterial) = PaletteAnalyzer.MaterialsFor(Sprite.SpriteFrames);
		foreach (Node child in GetChildren())
			if (child is Sprite2D or AnimatedSprite2D)
				_sprites.Add((CanvasItem)child);
		_shadow = GroundShadow.AttachTo(this, FootY);
		ShowHurtPalette(false);
		Player = GetTree().GetFirstNodeInGroup("player") as Player;
		GlobalPosition = GlobalPosition.Round();

		ScreenScroller scroller = MapManager.Instance?.Scroller;
		if (scroller != null)
		{
			Vector2 size = new(scroller.RoomSize.X, scroller.RoomSize.Y);
			HomeRoom = new Vector2I(
				Mathf.FloorToInt(GlobalPosition.X / size.X),
				Mathf.FloorToInt(GlobalPosition.Y / size.Y));
			_roomRect = new Rect2(new Vector2(HomeRoom.X * size.X, HomeRoom.Y * size.Y), size);
			_hasRoom = true;
		}

		CollisionLayer = PhysicsLayers.Enemies;
		CollisionMask = PhysicsLayers.World;
	}

	// "sealed" stops subclasses overriding this. They write Think() instead, so the order
	// below (recoil, then hit checks, then behavior) is the same for every enemy.
	public sealed override void _PhysicsProcess(double delta)
	{
		if (Player == null || !IsInstanceValid(Player) || !InCurrentRoom())
			return;

		if (_cloudTicks >= 0)
		{
			UpdateDeathCloud();
			return;
		}

		if (_fallTicks > 0)
		{
			UpdateFalling();
			return;
		}

		if (_recoilTicks > 0)
		{
			ApplyRecoil();
			if (!IsDying && Z == 0 && IsPitAt(GlobalPosition))
			{
				StartFalling();
				return;
			}
		}

		if (IsDying)
		{
			// The original keeps sliding back while dying, then turns into the cloud.
			if (_recoilTicks == 0)
				StartDeathCloud();
		}
		else
		{
			if (!Intangible)
			{
				CheckSwordHit();
				if (!IsDying)
					CheckTouchPlayer();
			}
			if (!IsDying)
				Think();
		}

		UpdateFlash();
		UpdateSpriteHeight();
	}

	protected virtual void UpdateSpriteHeight()
	{
		if (Sprite != null)
			Sprite.Position = new Vector2(0, -Mathf.Round(Height));

		_shadow.Visible = Z > 0 && _cloudTicks < 0 && !Player.IsSideView;
	}

	// Called by the sword check now, and later by arrows, bombs, the boomerang...
	// "source" is where the hit came from; the enemy is knocked away from it.
	public virtual void TakeDamage(int amount, Vector2 source)
	{
		if (IsDying)
			return;
			
		if (amount <= 0) {
			OnHarmlessHit(source);
			return;
		}

		Health -= amount;
		Sfx.Play(HitSound);
		_flashTicks = HitFlashTicks;
		StartRecoil(source);

		if (Health <= 0)
			Die();
	}

	protected virtual void Die()
	{
		IsDying = true;
		Sfx.Play(DeathSound);
		EmitSignal(SignalName.Killed);
	}

	// Moves by a speed in 1/16 px, one axis at a time (like Player.UpdateMovement).
	// Returns true if a wall stopped it, which is how walkers know to turn.
	protected bool Move(Vector2I speed)
	{
		_subpixel += speed;
		// >> 4 divides by 16 rounding DOWN, even for negative numbers, and & 15 keeps the
		// leftover 0..15. Together they split 1/16-px units into whole px + remainder.
		Vector2I whole = new(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new(_subpixel.X & 15, _subpixel.Y & 15);

		bool hitWall = false;
		if (whole.X != 0) hitWall |= Step(new Vector2(whole.X, 0));
		if (whole.Y != 0) hitWall |= Step(new Vector2(0, whole.Y));
		return hitWall;
	}

	private bool Step(Vector2 motion)
	{
		Vector2 target = GlobalPosition + motion;
		Vector2 allowed = ClampToRoom(target);
		bool hitEdge = allowed != target;

		motion = allowed - GlobalPosition;
		if (motion != Vector2.Zero && PitBlocks(GlobalPosition + motion))
			return true;

		bool hitWall = motion != Vector2.Zero && MoveAndCollide(motion) != null;
		return hitEdge || hitWall;
	}

	private Vector2 ClampToRoom(Vector2 p)
	{
		if (!_hasRoom)
			return p;

		return new Vector2(
			Mathf.Clamp(p.X, _roomRect.Position.X + RoomEdgeMargin, _roomRect.End.X - RoomEdgeMargin),
			Mathf.Clamp(p.Y, _roomRect.Position.Y + RoomEdgeMargin, _roomRect.End.Y - RoomEdgeMargin));
	}

	private bool PitBlocks(Vector2 target) => Z == 0 && _recoilTicks == 0 && IsPitAt(target);

	protected static bool IsPitAt(Vector2 point) =>
		TerrainMap.Instance != null && TerrainMap.Instance.At(point) == TerrainType.Pit;

	private void StartFalling()
	{
		_fallTicks = FallTicks;
		_recoilTicks = 0;
		_flashTicks = 0;
		Vector2 cell = (GlobalPosition / 16).Floor() * 16;
		_fallTarget = cell + new Vector2(8, 8);
		ShowHurtPalette(false);
	}

	private void UpdateFalling()
	{
		_fallTicks--;

		if (_fallTicks == 63)
			Sfx.Play(FallSound);

		if (_fallTicks < 64)
		{
			int phase = (_fallTicks >> 4) & 3;
			Vector2 toPit = _fallTarget - GlobalPosition;
			if (toPit.Length() > 0.5f)
				Slide(new Vector2I(Mathf.Sign(toPit.X), Mathf.Sign(toPit.Y)) * FallSpeeds[phase]);
			if (Sprite != null)
				Sprite.Scale = Vector2.One * FallScales[phase];
		}

		if (_fallTicks > 0)
			return;

		EmitSignal(SignalName.Killed);
		QueueFree();
	}

	// Knock this enemy away from a point. Subclasses can call it with their own speed
	// (the Genie's jar uses $20, for example).
	protected void StartRecoil(Vector2 from, int speed = RecoilSpeed)
	{
		// The original builds this vector with GetVectorTowardsLink; a normalized vector is
		// close enough to start with. Compare against an emulator if a diagonal hit looks off.
		Vector2 away = (GlobalPosition - from).Normalized() * speed;
		_recoilVelocity = new Vector2I(Mathf.RoundToInt(away.X), Mathf.RoundToInt(away.Y));
		_recoilTicks = RecoilTicks;
	}

	protected Vector2I DirectionToPlayer()
	{
		Vector2 d = Player.GlobalPosition - GlobalPosition;
		if (Mathf.Abs(d.Y) >= Mathf.Abs(d.X))
			return d.Y < 0 ? Vector2I.Up : Vector2I.Down;
		return d.X < 0 ? Vector2I.Left : Vector2I.Right;
	}

	// GetRandomByte & mask: a random number from 0 to mask (mask is 1, 3, 7, 15, 31, ...).
	protected static int Random(int mask) => (int)(GD.Randi() & (uint)mask);

	private void ApplyRecoil()
	{
		_recoilTicks--;
		Move(_recoilVelocity);
	}

	private void CheckSwordHit()
	{
		// While flashing from the last hit, the original ignores the sword. A swing lasts 14
		// ticks and the flash 24, so this is also what stops one swing hitting twice.
		if (IgnoresSword || _flashTicks > 0 || _recoilTicks > 0)
			return;
		if (!Player.TryGetSwordHitbox(out Rect2 sword) || !sword.Intersects(Hitbox))
			return;

		// Any sword contact cancels a charge (wSwordCharge = 0).
		Player.Charge = 0;
		Player.Charged = false;

		// ApplySwordDamagesToEnemy: spin, dash or a Piece of Power count as a stronger sword.
		// (The original's attack tunic does too; add your tunic check here.)
		bool strong = Player.IsSpinning || Player.IsDashing
			|| Inventory.Instance.ActivePowerUp == PowerUp.PieceOfPower;
		TakeDamage(DamageFrom(strong ? Weapon.SwordStrong : Weapon.Sword), Player.GlobalPosition);
	}

	private void CheckTouchPlayer()
	{
		// The original only checks every other tick, and alternates entities so they don't
		// all check on the same tick. XOR with our instance id gives the same spread.
		if (((Engine.GetPhysicsFrames() ^ GetInstanceId()) & 1) != 0)
			return;
		if ((Player.InAir && !Player.IsSideView) || ContactDamage <= 0)
			return;

		// CheckLinkCollisionWithEnemy: Link's hurtbox is 8x8 around his center.
		Vector2 d = (Player.GlobalPosition - new Vector2(GlobalPosition.X, GlobalPosition.Y - Height)).Abs();
		if (d.X < 4 + HitboxHalf.X && d.Y < 4 + HitboxHalf.Y) {
			if (Player.Blocks(DirectionToPlayer())) {
				OnShieldBash();
				return;
			}
			OnTouchPlayer();
		}
	}

	private void UpdateFlash()
	{
		if (_flashTicks > 0)
			_flashTicks--;
		ShowHurtPalette(_flashTicks > 0 && (_flashTicks & 4) != 0);
	}

	protected void ShowHurtPalette(bool hurt)
	{
		if (_normalMaterial == null) return;

		foreach (CanvasItem part in _sprites)
			part.Material = hurt ? _hurtMaterial : _normalMaterial;
	}

	private void StartDeathCloud()
	{
		_cloudTicks = DeathCloudTicks;
		if (Sprite != null)
			Sprite.Visible = false;

		if (DeathCloud != null)
		{
			// Like poof.tscn, the cloud scene's origin is its top-left corner (its sprite sits
			// at +8, +8), so place it 8 px up and left of our center.
			Node2D cloud = DeathCloud.Instantiate<Node2D>();
			cloud.ZIndex = 10;   // above Link and the objects layer, like SpawnEffect does
			GetParent().AddChild(cloud);
			cloud.GlobalPosition = GlobalPosition - new Vector2(8, 8);
		}
	}

	private void UpdateDeathCloud()
	{
		_cloudTicks--;
		if (_cloudTicks > 0)
			return;

		DropLoot();
		QueueFree();
	}

	// Enemies in other rooms wait. The original only runs the current room's entities.
	private bool InCurrentRoom()
	{
		ScreenScroller s = MapManager.Instance?.Scroller;
		if (s == null || !_hasRoom)
			return true;

		return HomeRoom == s.CurrentRoom;
	}
}
