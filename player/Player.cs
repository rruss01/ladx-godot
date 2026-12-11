using Godot;
using System.Collections.Generic;

public partial class Player : CharacterBody2D
{
	[Export] public ScreenScroller Scroller { get; set; }
	
	// --- Movement ---
	private const int StraightSpeed = 16; // $10
	private const int DiagonalSpeed = 12; // $0C
	private Vector2I _facing = Vector2I.Down;
	// Y starts at 8 to fix diagonal jitter
	private Vector2I _subpixel = new Vector2I(0, 8);
	public Vector2I Facing => _facing;
	private bool _canMove = true;
	public void LockMovement() => _canMove = false;
	private AnimatedSprite2D _sprite;
	private const int PushHoldTicks = 3;
	private int _pushTicks;

	// --- Palettes ---
	[Export] public Shader PaletteShader { get; set; }
	public int HurtFlashPeriod = 4;
	private ShaderMaterial _paletteMat;
	private SpritePalette _tunicPalette = SpritePalette.RedTunic;
	private int _flashTicks;
	private bool _showingHurt;
	private void OnInventoryChanged() => SetTunic((int)Inventory.Instance.Tunic);

	// --- Sword ---
	private static readonly int[] SwordSwingSteps = [3, 3, 8]; // draw, swing start, swing middle
	private const int SwordSwingFrames = 14; // sum of SwordSwingSteps
	private const int SwordReach = 12;
	private int _swingFrame = -1; // -1 = not swinging
	private int _spinCounter = 0; // 0 = not spinning. Counts down from 32
	private SwordSprite _sword;
	private SwordAudio _swordAudio;
	public bool IsSpinning => _spinCounter > 0;
	public int Charge { get; set; } = 0;
	public bool Charged { get; set; }
	[Export] public bool ShowSwordHitbox { get; set; } = false;
	private Node2D _swordDebug;
	private Vector2 _lastSlashProbe;
	private ulong _lastSlashFrame;
	public Vector2 SpriteTopLeftOffset { get; set; } = new Vector2(-8, -8);
	public bool SwordOut { get; private set; }
	private bool IsSwordEquipped() =>
		Inventory.Instance.GetEquipped(ItemButton.A) is Swingable ||
		Inventory.Instance.GetEquipped(ItemButton.B) is Swingable;

	// -- Sword Poke --
	[Export] public PackedScene ClinkScene { get; set; }
	private static readonly Vector2[] ClinkOffsets = [new(10, -4), new(-26, -4), new(-12, -26), new(-4, 10)];
	private const int PokeBlockedTicks = 12; // $0C
	private const int PokeDuration = 12;
	private int _blockedTicks, _pokeTicks, _pokeFrames;
	private bool IsPoking => _pokeFrames > 0;

	// --- Shield ---
	public bool IsShielding { get; private set; }
	public void RaiseShield() => IsShielding = true;
	public bool Blocks(Vector2I projectileDir) => IsShielding && Facing == -projectileDir;
	private bool IsShieldEquipped() => 
		Inventory.Instance.GetEquipped(ItemButton.A) is ItemShield ||
		Inventory.Instance.GetEquipped(ItemButton.B) is ItemShield;

	// --- Power bracelet ---
	private CarriedObject _carried;
	private ItemButton _carryButton;
	private AudioStream _throwSound;
	public bool IsCarrying => _carried != null && IsInstanceValid(_carried);
	public int PullProgress { get; private set; }
	public int AdvancePull() => ++PullProgress;
	public void ResetPull() => PullProgress = 0;

	// --- Roc's Feather ---
	private const int JumpVelocity = 32; // $20
	private const int Gravity = 2;
	private int _z, _vz, _airTicks;
	private Vector2 _spriteBase, _swordBase, _wandBase;
	public bool InAir { get; private set; }
	public float Height => _z / 16f;

	// --- Shovel ---
	private int _shovelTicks, _shovelTotal;
	private System.Action<int> _onShovelTick;
	public bool IsShoveling => _shovelTicks > 0;
	
	// --- Pegasus Boots ---
	private const int MaxBootsCharge = 32;
	private const int DashSpeed = 32;
	public int BootsCharge { get; private set; }
	public bool IsDashing { get; private set; }
	private bool _bootsHeld;
	public bool SwordForward => SwordOut || (IsDashing && IsSwordEquipped());
	public void StartDash() => IsDashing = true;

	// -- Pegasus Boots bounce --
	private const int BounceVelocity = 24;
	private const int BounceSpeed = DashSpeed / 4;
	private const int BounceScreenShakeFrames = 32;
	public bool IsBouncing { get; private set; }
	private Vector2I _bounceSpeed;
	
	[Signal] public delegate void BootsBumpedEventHandler(Vector2 point, bool vertical);
	[Export] public PackedScene DustScene { get; set; }
	private static readonly Vector2 DustOffset = new(-8, -2);
	private static readonly Vector2 BodyCenter = new Vector2(0, 3);
	private static readonly Vector2 BodyHalf = new Vector2(4, 5);
	private static readonly Vector2[][] NudgePoints =
	[
		[new(4.5f, 1.5f),   new(4.5f, 4.5f)],
		[new(-4.5f, 1.5f),  new(-4.5f, 4.5f)],
		[new(-1.5f, -2.5f), new(1.5f, -2.5f)],
		[new(-1.5f, 8.5f),  new(1.5f, 8.5f)],
	];
	private static readonly Vector2[][] CornerPoints =
	[
		[new(4.5f, -1.5f),  new(4.5f, 7.5f)],
		[new(-4.5f, -1.5f), new(-4.5f, 7.5f)],
		[new(-3.5f, -2.5f), new(3.5f, -2.5f)],
		[new(-3.5f, 8.5f),  new(3.5f, 8.5f)],
	];
	
	// --- Items ---
	private int _itemPoseTicks;
	public bool IsUsingItem => _itemPoseTicks > 0;
	private System.Action<int> _onPoseTick;
	private WandSprite _wand;
	private bool _usesWand;
	
	// buttons; input handling
	private static readonly ItemButton[] Buttons = { ItemButton.B, ItemButton.A };
	private static string ActionFor(ItemButton b) => b == ItemButton.B ? "button_b" : "button_a";
	public ItemButton SwordButton { get; private set; }
	private readonly bool[] _wasHeld = new bool[2];

	// --- Got-item sequence ---
	public Vector2 HeldItemTop { get; set; } = new(0, -16);
	[Export] public Material ItemIconMaterial { get; set; }
	private const int GetItemRiseTicks = 16;
	private const int GetItemJingleTick = 8;
	private const int GetItemTextTick = 38;
	private int _getItemTick; // 0: not getting
	private Sprite2D _heldIcon;
	private readonly Queue<string> _getItemKeys = new();
	private bool _getItemBoxOpen;
	private AudioStreamPlayer _jingle;
	private bool JingleStillPlaying() => (IsInstanceValid(_jingle) && _jingle.Playing) || (MusicManager.Instance?.JingleActive ?? false);
	public bool IsGettingItem => _getItemTick > 0;
	private AudioStream _getItemSound;
	private bool _getItemFanfare;

	// --- Terrain ---
	[ExportGroup("Terrain")]
	[Export] public Texture2D[] GrassFrames { get; set; }
	[Export] public Texture2D[] BrownGrassFrames { get; set; }
	[Export] public Texture2D RippleFrame { get; set; }
	[Export] public bool DebugTerrain { get; set; }
	private static readonly Vector2 TerrainProbe = new(0, 4);
	private static readonly Vector2[] LedgeProbes = [new(-3.5f, 8.5f), new(3.5f, 8.5f)];
	private static readonly Vector2 GrassOverlayPos = new(-9, 0);
	private static readonly Vector2 RippleOverlayPos = new(-8, 4);
	private const float ShallowWaterSink = 2f;

	// --- Shadow ---
	[ExportGroup("Shadow")]
	[Export] public Texture2D ShadowTexture { get; set; }
	[Export] public Color ShadowColor { get; set; } = new Color(0.06f, 0.06f, 0.1f);
	private static readonly Vector2 ShadowCenter = new(0, 6.5f);
	private static readonly string[] ShadowRows = [".######.", "########", ".######."];
	private Node2D _shadow;
	public float Sink => _terrain == TerrainType.ShallowWater ? ShallowWaterSink : 0f;
	private TerrainType _terrain = TerrainType.Floor;
	private bool _terrainSlowed;
	private int _steps = 7;   // the original's wConsecutiveStepsCount: +1 per tick with a direction held
	private Sprite2D _grassFx, _rippleFx;

	// --- Hazards ---
	private enum Hazard { None, Falling, Drowning }
	private Hazard _hazard = Hazard.None;
	private int _hazardTicks;
	private Vector2 _entryPosition; // wLinkMapEntryPosition

	private bool _ledgeHop;
	public bool IsLedgeHopping => _ledgeHop && InAir;
	public bool IsInHazard => _hazard != Hazard.None;

	private const int LedgePushTicks = 12;
	private const int LedgeHopVelocity = 28;
	private const int LedgeHopSpeed = 16;
	private int _ledgePushTicks;
	private Vector2I _hopVelocity;

	// pits
	private const int PitMaxSlipping = 24;
	private int _pitTicks;

	// --- Taking damage ---
	private const int InvincibleTicks = 80;
	private const int KnockbackTicks = 16;
	private const int KnockbackSpeed = 20;
	[Export] public AudioStream HurtSound { get; set; }
	private int _invincibleTicks, _knockbackTicks;
	private Vector2I _knockback;
	public bool IsInvincible => _invincibleTicks > 0;

	// SFX
	[ExportGroup("SFX")]
	[Export] public AudioStream JumpSound { get; set; }
	[Export] public AudioStream LandSound { get; set; }
	[Export] public AudioStream BootsSound { get; set; }
	[Export] public AudioStream BootsBumpSound { get; set; }
	[Export] public AudioStream GotItemSound { get; set; }
	[Export] public AudioStream ChestSound { get; set; }
	[Export] public AudioStream WadeSound { get; set; }
	[Export] public AudioStream FallSound { get; set; } 
	[Export] public AudioStream DrownSound { get; set; }
	[Export] public AudioStream LedgeHopSound { get; set; }

	// dpad struct to handle movement
	private readonly record struct DPad(bool Right, bool Left, bool Up, bool Down)
	{
		public int X => B(Right) - B(Left);
		public int Y => B(Down) - B(Up);
		public int Count => B(Right) + B(Left) + B(Up) + B(Down);
		public bool Opposing => (Right && Left) || (Up && Down);

		private static int B(bool value) => value ? 1 : 0;
	}

	public void FaceDpad() => UpdateFacing(ReadDpad());

	public override void _Ready()
	{
		AddToGroup("player");
		ProcessPhysicsPriority = -1;
		_sprite = GetNode<AnimatedSprite2D>("Sprite");
		GlobalPosition = GlobalPosition.Round();
		SafeMargin = 0.01f;
		_sword = GetNode<SwordSprite>("Sword");
		_wand = GetNode<WandSprite>("Wand");
		_swordAudio = GetNode<SwordAudio>("SwordAudio");
		_spriteBase = _sprite.Offset;
		_swordBase = _sword.Offset;
		_wandBase = _wand.Offset;
		_grassFx = MakeOverlay(GrassOverlayPos);
		_rippleFx = MakeOverlay(RippleOverlayPos);
		_shadow = new Node2D { Position = ShadowCenter, Visible = false };
		AddChild(_shadow);
		MoveChild(_shadow, 0);
		_shadow.Draw += DrawShadow;
		_swordDebug = new Node2D { TopLevel = true, ZIndex = 100 };
		AddChild(_swordDebug);
		_swordDebug.Draw += DrawSwordDebug;
		SetupPalette();
		if (Inventory.Instance != null)
		{
			Inventory.Instance.CollectiblesChanged += OnInventoryChanged;
			OnInventoryChanged();   // apply the saved tunic immediately
		}
		_entryPosition = GlobalPosition;
		if (Scroller != null)
			Scroller.RoomChanged += OnRoomChanged;
	}
	public override void _ExitTree()
	{
		if (Scroller != null && IsInstanceValid(Scroller))
			Scroller.RoomChanged -= OnRoomChanged;
		if (Inventory.Instance != null)
			Inventory.Instance.CollectiblesChanged -= OnInventoryChanged;
	}

	private void SetupPalette()
	{
		if (PaletteShader == null) return;
		_paletteMat = new ShaderMaterial { Shader = PaletteShader };
		_sprite.Material = _paletteMat;   // body
		RefreshPalette();
	}

	public void SetTunic(int tunicType)
	{
		_tunicPalette = SpritePalette.ForTunic(tunicType);
		RefreshPalette();
	}

	public void StartHurtFlash(int ticks) => _flashTicks = ticks;

	public bool Hurt(int halfHearts, Vector2 source)
	{
		if (_invincibleTicks > 0 || IsGettingItem || IsInHazard) return false;

		Inventory.Instance.TakeDamage(halfHearts);
		PlayOneShot(HurtSound);
		_invincibleTicks = InvincibleTicks;
		StartHurtFlash(InvincibleTicks);
		ResetBoots();

		Vector2 away = (GlobalPosition - source).Normalized() * KnockbackSpeed;
		_knockback = new Vector2I(Mathf.RoundToInt(away.X), Mathf.RoundToInt(away.Y));
		_knockbackTicks = KnockbackTicks;
		return true;
	}

	private void RefreshPalette()
	{
		if (_paletteMat == null) return;
		(_showingHurt ? SpritePalette.Hurt : _tunicPalette).Apply(_paletteMat);
	}

	private void UpdatePaletteFlash()
	{
		bool wantHurt = _flashTicks > 0 && ((_flashTicks / HurtFlashPeriod) & 1) == 0;
		if (_flashTicks > 0) _flashTicks--;

		if (wantHurt == _showingHurt) return;   // only touch the material on change
		_showingHurt = wantHurt;
		RefreshPalette();
	}

	private void Respawn(int damage) {
		GlobalPosition = _entryPosition;
		_subpixel = new Vector2I(0, 8); 
		_sprite.Visible = true;
		_sprite.Scale = Vector2.One;
		_hazard = Hazard.None;
		_hazardTicks = 0;
		_pitTicks = 0;

		if (damage > 0)
			Inventory.Instance.TakeDamage(damage);

		StartHurtFlash(64);
	}

	private void OnRoomChanged(Vector2I room) => _entryPosition = GlobalPosition;

	private Sprite2D MakeOverlay(Vector2 topLeft)
	{
		Sprite2D s = new() { Centered = false, Position = topLeft, Visible = false };
		AddChild(s);
		return s;
	}

	private void UpdateMovement()
	{
		DPad dpad = ReadDpad();
		bool bootsActive = BootsCharge > 0 || IsDashing;

		// Speed in 1/16 px for this tick (opposing keys cancel everything)
		Vector2I speed = Vector2I.Zero;
		if (_knockbackTicks > 0)
		{
			_knockbackTicks--;
			speed = _knockback;
		}
		else if (IsBouncing)
		{
			speed = _bounceSpeed;
		}
		else if (IsDashing) {
			speed = _facing * DashSpeed;
		}
		else if (!dpad.Opposing)
		{
			int s = (dpad.X != 0 && dpad.Y != 0) ? DiagonalSpeed : StraightSpeed;
			speed = new Vector2I(dpad.X * s, dpad.Y * s);
		}
		
		if (_ledgeHop) {
			if (InAir)
				speed = Vector2I.Zero;
			else 
				FinishLedgeHop();
		}
		
		if ((_terrainSlowed || IsShielding) && (Engine.GetPhysicsFrames() & 3) == 0)
			speed = Vector2I.Zero;

		if (_terrain == TerrainType.Pit)
		{
			ulong slipMask = _pitTicks >= PitMaxSlipping ? 7UL : 1UL;
			if ((Engine.GetPhysicsFrames() & slipMask) != 0)
				speed = Vector2I.Zero;
		}

		// accumulate, then split into whole pixels + leftover fraction
		_subpixel += speed;
		Vector2I whole = new Vector2I(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new Vector2I(_subpixel.X & 15, _subpixel.Y & 15);

		// mimics LADX wall slide
		bool blocked = false;
		if (whole.X != 0) blocked |= MoveAxis(new Vector2(whole.X, 0));
		if (whole.Y != 0) blocked |= MoveAxis(new Vector2(0, whole.Y));

		bool slashed = false;
		if (IsDashing && SwordForward)
		{
			Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);
			slashed = SlashAt(probe);
		}

		if (TryDirectionalLedge(dpad)) 
			return;

		if (!slashed && IsDashing && blocked && HitWallHeadOn())
			StartBounce();

		UpdateFacing(dpad);
		UpdateSwordPoke(dpad, blocked);
		
		bool pushing = blocked && !InAir && !IsShielding && !IsDashing
			   && !IsBouncing && !SwordOut && !IsCarrying;

		if (pushing)
			_pushTicks = PushHoldTicks;
		else if (_pushTicks > 0)
			_pushTicks--;

		if (SwordForward) {
			bool glow = Charged && (Engine.GetPhysicsFrames() & 4) != 0;
			_sword.ShowPose(_facing, glow ? _sword.GlowPose : _sword.HoldPose);
			switch (FacingDirection()) {
				case "up":
					_sword.Position += new Vector2(0, 3);
					break;
				case "down":
					_sword.Position -= new Vector2(0, 3);
					break;
				case "right":
					_sword.Position += new Vector2(_facing.X < 0 ? 3 : -3, 0);
					break;
			}
		}
		
		if (InAir && ShowJumpPose())
			return;

		// Walking animation = any d-pad direction held, even if blocked or cancelled
		string state = (dpad.Count > 0 || bootsActive) ? "walk" : "idle";
		if (IsCarrying)
			state = $"carry-{state}";
		else if (_pushTicks > 0)
			state = "push";
		else if (IsShieldEquipped())
			state = (IsShielding ? "block" : "shield") + state;
		_sprite.Play($"{state}-{FacingDirection()}");
		_sprite.FlipH = _facing.X < 0;

		if (IsPoking) {
			_sprite.Animation = "attack-" + FacingDirection();
			_sprite.Frame = 2;
			_sprite.Pause();
			_sprite.FlipH = _facing.X < 0;
			_sword.ShowPose(_facing, 2);
		}
		
		_sprite.SpeedScale = !bootsActive ? 1f : (!IsDashing && dpad.Count > 0) ? 3f : 2f;
	}
	
	private bool MoveAxis(Vector2 motion) {
		KinematicCollision2D hit = MoveAndCollide(motion);
		if (hit != null)
			TryCornerNudge(motion);

		GlobalPosition = GlobalPosition.Round();
		return hit != null && hit.GetNormal().Dot(_facing) < 0;
	}
	
	private void TryCornerNudge(Vector2 motion) {
		Vector2I dir = new(Mathf.Sign(motion.X), Mathf.Sign(motion.Y));
		int i = SwordHitbox.DirectionIndex(dir);
		Vector2[] p = NudgePoints[i];
		Vector2 side = (p[1] - p[0]).Sign();

		bool first = IsSolidAt(GlobalPosition + p[0]);
		bool second = IsSolidAt(GlobalPosition + p[1]);
		if (first && second) return;
		if (first != second)
		{
			MoveAndCollide(first ? side : -side);
			return;
		}

		Vector2[] c = CornerPoints[i];
		bool low = IsSolidAt(GlobalPosition + c[0]);
		bool high = IsSolidAt(GlobalPosition + c[1]);
		if (low != high)
			MoveAndCollide(low ? side : -side);
	}

	// Facing only changes when exactly one direction is held (otherwise it's kept)
	private void UpdateFacing(DPad dpad)
	{
		if (dpad.Count == 1 && !SwordOut && !IsDashing && !IsBouncing)
			_facing = new Vector2I(dpad.X, dpad.Y);
	}

	private string FacingDirection()
	{
		if (_facing.X != 0)
			return "right";
		return _facing.Y < 0 ? "up" : "down";
	}
	
	private bool ShowJumpPose() {
		string animation = "jump-" + FacingDirection();
		if (SwordOut || IsBouncing) // i think this is how the game does it
			return false;

		// The original steps to the next jump frame every 8 ticks and holds the last one.
		int frame = Mathf.Min(_airTicks / 8, 2);
		frame = Mathf.Min(frame, _sprite.SpriteFrames.GetFrameCount(animation) - 1);

		_sprite.Animation = animation;
		_sprite.Frame = frame;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;
		return true;
	}
	
	public bool IsSolidAt(Vector2 point) {
		var query = new PhysicsPointQueryParameters2D {
			Position = point,
			CollisionMask = CollisionMask,
			CollideWithBodies = true,
			CollideWithAreas = false,
			Exclude = new Godot.Collections.Array<Rid> { GetRid() }
		};
		return GetWorld2D().DirectSpaceState.IntersectPoint(query, 1).Count > 0;
	}
	
	public void BeginShovelPose(int ticks, System.Action<int> onTick = null)
	{
		_shovelTotal = _shovelTicks = ticks;
		_onShovelTick = onTick;
		Velocity = Vector2.Zero;
		EndSwordHold();
	}
	
	public void ChargeBoots() {
		_bootsHeld = true;
		if (IsDashing || InAir) return;
		if (++BootsCharge < MaxBootsCharge) return;
		IsDashing = true;
		EndSwordHold();
	}
	
	public void ResetBoots() { 
		if (!IsDashing && BootsCharge == 0) return;
		IsDashing = false;
		if (!SwordOut) _sword.HideSword();
		BootsCharge = 0;
		_sprite.SpeedScale = 1f;
	}
	
	private void UpdateBoots() {
		if (!_bootsHeld) ResetBoots();
		_bootsHeld = false;
		
		if ((BootsCharge > 0 || IsDashing) && !InAir && (Engine.GetPhysicsFrames() & 7) == 0) {
			PlayOneShot(_terrain == TerrainType.ShallowWater ? WadeSound : BootsSound);
			if (_terrain != TerrainType.ShallowWater)
				SpawnFx(DustScene, GlobalPosition + DustOffset);
		}
	}

	private (Vector2 a, Vector2 b) LeadingPoints()
	{
		Vector2 f = new(_facing.X, _facing.Y);
		Vector2 c = GlobalPosition + BodyCenter;
		Vector2 lead = c + new Vector2(f.X * (BodyHalf.X + 0.5f), f.Y * (BodyHalf.Y + 0.5f));
		Vector2 spread = new(Mathf.Abs(f.Y) * (BodyHalf.X - 1.5f), 
							 Mathf.Abs(f.X) * (BodyHalf.Y - 1.5f));
		return (lead + spread, lead - spread);
	}

	private bool HitWallHeadOn()
	{
		var (a, b) = LeadingPoints();
		return IsSolidAt(a) && IsSolidAt(b);
	}

	private bool TryDirectionalLedge(DPad dpad)
	{
		if (InAir || IsSpinning || TerrainMap.Instance == null || !LedgeAhead())
		{
			_ledgePushTicks = 0;
			return false;
		}

		// Dashing hops at once. Walking has to push for 12 ticks.
		if (!IsDashing)
		{
			bool holding = _facing.X != 0 ? dpad.X == _facing.X : dpad.Y == _facing.Y;
			if (!holding) { _ledgePushTicks = 0; return false; }
			if (++_ledgePushTicks < LedgePushTicks) return false;
		}

		StartDirectionalHop();
		return true;
	}

	private void StartDirectionalHop()
	{
		ResetBoots();
		_ledgePushTicks = 0;
		_pushTicks = 0;
		_ledgeHop = true;
		_hopVelocity = _facing * LedgeHopSpeed;
		StartAir(LedgeHopVelocity);
		PlayOneShot(LedgeHopSound);
	}

	private void UpdateLedgeHop()
	{
		if (_hopVelocity == Vector2I.Zero) return;   // the downward drop falls in place

		_subpixel += _hopVelocity;
		Vector2I whole = new(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new(_subpixel.X & 15, _subpixel.Y & 15);
		GlobalPosition += whole;
		ShowJumpPose();
	}

	private void FinishLedgeHop()
	{
		_ledgeHop = false;
		if (_hopVelocity != Vector2I.Zero)
		{
			// The original trusts the room layout to give Link somewhere to land. This is a
			// safety net for a bad mask: walk him forward until he's clear, and tell you.
			Vector2 step = new(_hopVelocity.X >> 4, _hopVelocity.Y >> 4);
			int nudged = 0;
			while (!BodyFreeAt(GlobalPosition) && nudged < 16) { GlobalPosition += step; nudged++; }
			if (nudged > 0)
				GD.PushWarning($"Ledge hop landed in a wall at {GlobalPosition}; nudged {nudged} px.");
		}
		_hopVelocity = Vector2I.Zero;
	}

	// Either leading point on a ledge that hops the way Link faces.
	private bool LedgeAhead()
	{
		var (a, b) = LeadingPoints();
		return TerrainMap.HopDirection(TerrainMap.Instance.At(a)) == _facing
			|| TerrainMap.HopDirection(TerrainMap.Instance.At(b)) == _facing;
	}

	private void StartBounce()
	{
		ResetBoots();

		_bounceSpeed = new Vector2I(-_facing.X * BounceSpeed, -_facing.Y * BounceSpeed);
		_subpixel = Vector2I.Zero;
		IsBouncing = true;

		InAir = true;
		_z = 0;
		_vz = BounceVelocity;
		_airTicks = 0;

		PlayOneShot(BootsBumpSound);
		bool vertical = _facing.Y != 0;
		Vector2 hit = GlobalPosition + new Vector2(_facing.X * 16, _facing.Y * 16);
		EmitSignal(SignalName.BootsBumped, hit, vertical);
		if (GetViewport().GetCamera2D() is ScreenScroller cam)
			cam.Shake(BounceScreenShakeFrames, vertical);
	}
	
	public void StartAir(int vz, bool jumpSound = false) {
		if (InAir) return;
		if (jumpSound) PlayOneShot(JumpSound);
			
		InAir = true;
		_z = 0;
		_vz = vz;
		_airTicks = 0;
	}
	
	private void UpdateAir() {
		if (!InAir) { return; }
		
		_airTicks++;
		_z += _vz;
		_vz -= Gravity;
		
		if (_z <= 0) {
			_z = 0;
			InAir = false;
			
			bool wasBouncing = IsBouncing;
			IsBouncing = false;
		
			if (!wasBouncing)
				PlayOneShot(LandSound);
		}
		ApplySpriteOffset();
	}

	private void DrawShadow()
	{
		if (ShadowTexture != null)
		{
			_shadow.DrawTexture(ShadowTexture, -ShadowTexture.GetSize() / 2);
			return;
		}

		float top = -ShadowRows.Length / 2f;
		for (int y = 0; y < ShadowRows.Length; y++)
			for (int x = 0; x < ShadowRows[y].Length; x++)
				if (ShadowRows[y][x] == '#')
					_shadow.DrawRect(new Rect2(x - ShadowRows[y].Length / 2f, top + y, 1, 1), ShadowColor);
	}

	private void ApplySpriteOffset()
	{
		_shadow.Visible = InAir;
		Vector2 lift = new Vector2(0, -Mathf.Round(_z / 16f));
		Vector2 sink = new(0, Sink);
		_sprite.Offset = _spriteBase + lift + sink;
		_sword.Offset = _swordBase + lift + sink;
		_wand.Offset = _wandBase + lift + sink;
	}

	private void UpdateButtonEdges() {
		foreach (ItemButton button in Buttons)
		{
			bool held = Input.IsActionPressed(ActionFor(button));
			if (_wasHeld[(int)button] && !held) {
				Inventory.Instance.GetEquipped(button)?.OnRelease(this, button);
				if (button == SwordButton && SwordOut)
					EndSwordHold();
			}
			_wasHeld[(int)button] = held;
		}
	}

	public void BeginItemPose(int ticks, System.Action<int> onTick = null, bool showWand = false) 
	{ 
		_itemPoseTicks = ticks;
		_onPoseTick = onTick;
		_usesWand = showWand;
	}

	private void UpdateItemPose()
	{
		_itemPoseTicks--;

		_sprite.Animation = "item-" + FacingDirection();
		_sprite.Frame = 0;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;

		if (_usesWand)
			_wand.ShowPose(_facing, _itemPoseTicks >= 8 ? 0 : 1);

		_onPoseTick?.Invoke(_itemPoseTicks);
		if (_itemPoseTicks == 0) { 
			_onPoseTick = null; 
			_wand.HideWand();
			_usesWand = false;
		}
	}

	private void UpdateShovel()
	{
		_shovelTicks--;

		if (_shovelTicks > 0)
		{
			int frame = ((_shovelTotal - _shovelTicks) >> 4) & 1;
			_sprite.Animation = "shovel-" + FacingDirection();
			_sprite.Frame = frame;
			_sprite.Pause();
			_sprite.FlipH = _facing.X < 0; 
		}

		_onShovelTick?.Invoke(_shovelTicks);
		if (_shovelTicks == 0) _onShovelTick = null;
	}

	public override void _PhysicsProcess(double delta)
	{
		_swordDebug.Visible = ShowSwordHitbox;
		if (ShowSwordHitbox) _swordDebug.QueueRedraw();

		IsShielding = false;
		_canMove = true;
		UpdateButtonEdges();
		UpdatePaletteFlash();
		if (_invincibleTicks > 0) _invincibleTicks--;
		UpdateBoots();
		UpdateAir();
		UpdateTerrain();
		if (UpdateHazards()) return;
		if (IsLedgeHopping) { UpdateLedgeHop(); return; }
		if (IsGettingItem) { UpdateGetItem(); return; }
		if (_spinCounter > 0) { UpdateSpin(); return; }
		if (_swingFrame >= 0) { UpdateSwing(); return; }
		if (IsShoveling) { UpdateShovel(); if (IsShoveling) return; }
		if (IsUsingItem) { UpdateItemPose(); return; }
		if (UpdateBracelet()) { return; }

		if (!IsCarrying)
		{
			if (TryOpenChest()) return;
			foreach (ItemButton button in Buttons) {
				if (!Input.IsActionJustPressed(ActionFor(button))) { continue; }
				Inventory.Instance.GetEquipped(button)?.OnPress(this, button);
				if (_swingFrame >= 0 || IsUsingItem || IsShoveling) { return; }
			}
		}

		foreach (ItemButton button in Buttons)
			if (Input.IsActionPressed(ActionFor(button)))
				Inventory.Instance.GetEquipped(button)?.OnHeld(this, button);
		
		if (!_canMove) { return; }
		UpdateMovement();
	}
	
	private bool TryOpenChest() {
		if (InAir || _facing != Vector2I.Up) return false;
		if (!Input.IsActionJustPressed("button_a") && !Input.IsActionJustPressed("button_b")) return false;
		
		Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);

		// Ask first, change later
		if (InteractiveTiles.Instance?.CanInteract(probe, Interaction.Open) != true) return false;
	
		ItemId? contents = ChestContents.For(
			MapManager.Instance.CurrentMapId,
			MapManager.Instance.Scroller.CurrentRoom);
		if (contents is not ItemId item) return false; // no entry: leave the chest closed
		if (!ItemGrants.Give(item)) return false;
	
		InteractiveTiles.Instance.TryInteract(probe, Interaction.Open);
	
		Texture2D icon = ItemCatalog.Load()?.Get(item)?.WorldSprite;
		PlayOneShot(ChestSound);
		BeginGetItem(item, icon, ItemIconMaterial, ItemMessages.KeysFor(item, false));
		return true;
	}

	private void UpdateSwordPoke(DPad dpad, bool blocked) {
		if (IsDashing && SwordForward) return;
		
		if (IsPoking)
		{
			Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);
			if (_pokeFrames == PokeDuration)
			{
				Charge = 0; Charged = false;
				if (!SlashAt(probe) && IsSolidAt(probe))
					Clink(probe);
			}
			LockMovement();
			_pokeFrames--;
			return;
		}

		bool pushingForward = _facing.X != 0 ? dpad.X == _facing.X : dpad.Y == _facing.Y;
		Vector2 p = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);

		if (SwordOut && !IsDashing && pushingForward && blocked && IsSolidAt(p))
			_blockedTicks++;
		else
			_blockedTicks = 0;

		if (_blockedTicks >= PokeBlockedTicks)
		{
			_blockedTicks = 0;
			_pokeFrames = PokeDuration;
		}
	}
	
	private void Clink(Vector2 probe) {
		_swordAudio.PlayClink();
		SpawnFx(ClinkScene, GlobalPosition + ClinkOffsets[SwordHitbox.DirectionIndex(_facing)]);
	}

	private void SpawnFx(PackedScene scene, Vector2 topLeft)
	{
		if (scene == null) return;
		Node2D fx = scene.Instantiate<Node2D>();
		GetParent().AddChild(fx);
		GetParent().MoveChild(fx, GetIndex());
		fx.GlobalPosition = topLeft.Round();
	}

	public void EndSwordHold()
	{
		Charge = 0;
		Charged = false;
		SwordOut = false;
		_sword.HideSword();
	}

	public void PlayChargedSound() => _swordAudio.PlayCharged();

	private DPad ReadDpad()
	{
		return new DPad(
			Right: Input.IsActionPressed("ui_right"),
			Left: Input.IsActionPressed("ui_left"),
			Up: Input.IsActionPressed("ui_up"),
			Down: Input.IsActionPressed("ui_down")
		);
	}

	public void StartSwing(bool chargeable, ItemButton button)
	{
		SwordButton = button;
		SwordOut = chargeable;
		UpdateFacing(ReadDpad());
		Velocity = Vector2.Zero;
		Charge = 0;
		_swingFrame = 0;
		UpdateSwing();
		_swordAudio.PlaySwing();
	}

	private void UpdateSwing()
	{
		int pose = 0;
		if (_swingFrame >= SwordSwingSteps[0] + SwordSwingSteps[1])
			pose = 2;
		else if (_swingFrame >= SwordSwingSteps[0])
			pose = 1;

		_sprite.Animation = "attack-" + FacingDirection();
		_sprite.Frame = pose;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;
		_sword.ShowPose(_facing, pose);
		ProbeSword();

		_swingFrame++;
		if (_swingFrame >= SwordSwingFrames) {
			_swingFrame = -1;
			if (!SwordOut)
				_sword.HideSword();
		}
	}
	
	private int SwordState() {
		if (IsPoking) return SwordHitbox.StateSwingMiddle;

		if (_swingFrame >= 0) {
			if (_swingFrame < SwordSwingSteps[0]) return SwordHitbox.StateDraw;
			if (_swingFrame < SwordSwingSteps[0] + SwordSwingSteps[1]) return SwordHitbox.StateSwingStart;
			return SwordHitbox.StateSwingMiddle;
		}
		return SwordForward ? SwordHitbox.StateHolding : SwordHitbox.StateNone;
	}

	public bool TryGetSwordHitbox(out Rect2 hitbox)
	{
		// While spinning, the sword hurts everything in a 48x48 box around Link.
		Vector2 topLeft = GlobalPosition + SpriteTopLeftOffset - new Vector2(0, Mathf.Round(Height));

		if (_spinCounter > 0)
		{
			hitbox = SwordHitbox.SpinBox(topLeft);
			return true;
		}

		return SwordHitbox.TryGetBox(_facing, SwordState(), topLeft, out hitbox);
	}

	private bool SlashAt(Vector2 probe)
	{
		_lastSlashProbe = probe;
		_lastSlashFrame = Engine.GetPhysicsFrames();
		return InteractiveTiles.Instance?.TryInteract(probe, Interaction.Slash) == true;
	}

	private void DrawSwordDebug()
	{
		if (TryGetSwordHitbox(out Rect2 box))
			_swordDebug.DrawRect(box, new Color(1, 0, 0, 0.35f));

		if (Engine.GetPhysicsFrames() - _lastSlashFrame <= 1)
		{
			Vector2 cell = (_lastSlashProbe / 16).Floor() * 16;
			_swordDebug.DrawRect(new Rect2(cell, new Vector2(16, 16)), Colors.Yellow, false);
			_swordDebug.DrawCircle(_lastSlashProbe, 1.5f, Colors.Yellow);
		}
	}

	private void ProbeSword() {
		Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);
		SlashAt(probe);
	}

	public void StartSpin()
	{
		_spinCounter = SpinAttack.StartCounter;
		_swordAudio.PlaySpinAttack();
	}

	private void UpdateSpin()
	{
		_spinCounter--;

		// Pose number 7..0 becomes step 0..7 of the table, which is written in time order.
		int pose = _spinCounter >> 2;
		int step = 7 - pose;
		int facing = SwordHitbox.DirectionIndex(_facing);

		int bodyDirection = SpinAttack.BodyDirection[facing][step];
		int swordDirection = SpinAttack.SwordDirection[facing][step];

		// Link's body has its own frame for every direction, so it never needs flipping here.
		_sprite.Animation = "spin-attack";
		_sprite.Frame = SpinAttack.BodyFrame(bodyDirection);
		_sprite.Pause();
		_sprite.FlipH = false;

		_sword.ShowSpinPose(swordDirection);

		// Cut whatever is in the tile the sword tip is touching, every tick, like a normal swing.
		Vector2 probe = GlobalPosition + SpriteTopLeftOffset + SpinAttack.TileProbe[swordDirection];
		SlashAt(probe);

		// The extra frames drop.
		if ((Engine.GetPhysicsFrames() & 3) == 0)
			_spinCounter--;

		if (_spinCounter <= 0)
		{
			_spinCounter = 0;
			_sword.HideSword();
		}
	}

	private bool UpdateBracelet()
	{
		// --- Already holding something ---
		if (_carried == null) return false;
		if (!IsInstanceValid(_carried)) { _carried = null; return false; }
		if (!_carried.IsLifted) { ShowPose("grab", 1, "idle"); return true; }

		if (ThrowPressed())
		{
			_carried.Throw(_facing);
			PlayOneShot(_throwSound);
			_carried = null;
			return true;
		}
		return false;
	}

	public void BeginCarrying(CarriedObject carried, ItemButton button, AudioStream throwSound)
	{
		_carried = carried;
		_carryButton = button;
		_throwSound = throwSound;
		GetParent().AddChild(carried);
	}

	private bool ThrowPressed() => Input.IsActionJustPressed(ActionFor(_carryButton));
	
	public void BeginGetItem(ItemId item, Texture2D icon, Material material, params string[] messageKeys)
	{
		_getItemTick = 1;
		ItemEntry entry = ItemCatalog.Load()?.Get(item);
		_getItemSound = entry?.GetSound ?? GotItemSound;
		_getItemFanfare = entry?.GetSoundIsFanfare ?? false;
		_getItemKeys.Clear();
		foreach (string key in messageKeys)
			if (!string.IsNullOrEmpty(key))
				_getItemKeys.Enqueue(key);
		_getItemBoxOpen = false;

		_heldIcon = new Sprite2D { Texture = icon, Material = material, ZIndex = 1 };
		AddChild(_heldIcon);
	}
	
	private void UpdateGetItem() {
		_getItemTick++;
	
		// The original's got-item pose always faces the camera. Use your own animation if you
		// have one named "getitem"; otherwise fall back to the item pose.
		string animation = _sprite.SpriteFrames.HasAnimation("get-item") ? "get-item" : "item-down";
		ShowFrame(animation, 0);
	
		// Rise for 16 ticks, then hold.
		float t = Mathf.Min(_getItemTick, GetItemRiseTicks) / (float)GetItemRiseTicks;
		_heldIcon.Position = HeldItemTop * t + new Vector2(0, Sink);
	
		if (_getItemTick == GetItemJingleTick) {
			if (_getItemFanfare) MusicManager.Instance.PlayJingle(_getItemSound);
			else _jingle = Sfx.Play(_getItemSound);
		}
	
		if (_getItemTick >= GetItemTextTick && !_getItemBoxOpen && !JingleStillPlaying())
		{
			if (_getItemKeys.Count == 0)
			{
				EndGetItem();
				return;
			}
			if (TextBox.Instance.OpenKey(_getItemKeys.Peek()))
			{
				_getItemKeys.Dequeue();
				_getItemBoxOpen = true;
				// The box pauses the game, so this signal is how we hear it close.
				TextBox.Instance.Connect(TextBox.SignalName.Finished,
					Callable.From(OnGetItemTextFinished), (uint)GodotObject.ConnectFlags.OneShot);
			}
				// Open() can return false (cooldown, or the game is paused): it'll retry next tick.
		}
	}

	private void EndGetItem()
	{
		_getItemTick = 0;
		_heldIcon?.QueueFree();
		_heldIcon = null;
	}

	private void OnGetItemTextFinished() => _getItemBoxOpen = false;
	
	public void ShowPose(string name, int frame, string fallback)
	{
		string animation = $"{name}-{FacingDirection()}";
		if (!_sprite.SpriteFrames.HasAnimation(animation))
			animation = $"{fallback}-{FacingDirection()}";

		_sprite.Animation = animation;
		_sprite.Frame = Mathf.Min(frame, _sprite.SpriteFrames.GetFrameCount(animation) - 1);
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;
	}
	
	public void ShowFrame(string animation, int frame) {
		_sprite.Animation = animation;
		_sprite.Frame = frame;
		_sprite.Pause();
		_sprite.FlipH = false;
	}

	private void UpdateTerrain()
	{
		// Like the original, ground physics only apply while Link is on the ground.
		TerrainType terrain = TerrainType.Floor;
		if (!InAir && TerrainMap.Instance != null)
			terrain = TerrainMap.Instance.At(GlobalPosition + TerrainProbe);

		if (DebugTerrain && terrain != _terrain)
			GD.Print($"Terrain under Link: {_terrain} -> {terrain}");
		_terrain = terrain;

		// Both tall grass and shallow water are GROUND_STATUS_SLOW in the original.
		_terrainSlowed = terrain is TerrainType.TallGrass or TerrainType.TallGrassYellow or TerrainType.ShallowWater;

		DPad dpad = ReadDpad();
		if (dpad.Count > 0)
			_steps = (_steps + 1) & 0xFF;
		else if (BootsCharge == 0)
			_steps = 7;
		
		ulong frame = Engine.GetPhysicsFrames();

		_grassFx.Visible = terrain is TerrainType.TallGrass or TerrainType.TallGrassYellow;
		if (_grassFx.Visible)
			_grassFx.Texture = terrain is TerrainType.TallGrass ? GrassFrames[(_steps >> 3) & 1] : BrownGrassFrames[(_steps >> 3) & 1];

		_rippleFx.Visible = terrain == TerrainType.ShallowWater;
		if (_rippleFx.Visible)
			_rippleFx.Texture = RippleFrame;
			
		float rippleShift = _facing.X switch
		{
			< 0 => 1,    // facing left  -> 1 px right
			> 0 => -1,   // facing right -> 1 px left
			_ => 0       // facing up/down -> no shift
		};
		_rippleFx.Position = RippleOverlayPos + new Vector2(rippleShift, 0);

		// Splash: every 16th frame while a direction is held (not during the got-item pose).
		if (terrain == TerrainType.ShallowWater && dpad.Count > 0 && !IsGettingItem
			&& (frame & 0x0F) == 0 && WadeSound != null)
			PlayOneShot(WadeSound);
			
		ApplySpriteOffset();
	}

	private bool UpdateHazards()
	{
		switch (_hazard)
		{
			case Hazard.Falling:  UpdateFalling();  return true;
			case Hazard.Drowning: UpdateDrowning(); return true;
		}

		if (_terrain == TerrainType.Pit)
			UpdatePit();
		else
			_pitTicks = 0;

		if (_hazard == Hazard.None && _terrain == TerrainType.DeepWater)
			StartDrowning();

		if (_hazard == Hazard.None)
			TryLedgeHop(ReadDpad());

		return _hazard != Hazard.None;
	}

	private bool TryLedgeHop(DPad dpad)
	{
		if (InAir || dpad.Y <= 0 || TerrainMap.Instance == null)
			return false;

		foreach (Vector2 offset in LedgeProbes)
		{
			Vector2 p = GlobalPosition + offset;
			if (TerrainMap.Instance.At(p) != TerrainType.Ledge)
				continue;
			
			if ((Mathf.FloorToInt(p.Y) & 15) < 8)
				continue;
			
			StartLedgeHop();
			return true;
		}
		return false;
	}

	private void StartLedgeHop()
	{
		_ledgeHop = true;
		_hopVelocity = Vector2I.Zero;
		ResetBoots();

		Vector2 start = new(Mathf.Floor(GlobalPosition.X / 16f) * 16 + 8, GlobalPosition.Y);

		int drop = 16;
		while (drop < 64 && !BodyFreeAt(start + new Vector2(0, drop)))
			drop += 8;

		GlobalPosition = start + new Vector2(0, drop);
		_subpixel = new Vector2I(0, 8);
		InAir = true;
		_z = drop * 16;   // _z is in 1/16 px
		_vz = 0;
		_airTicks = 0;
		ApplySpriteOffset();   // don't wait for UpdateAir, or the sprite pops for one tick

		PlayOneShot(LedgeHopSound);
	}

	private bool BodyFreeAt(Vector2 pos)
	{
		Vector2 c = pos + BodyCenter;
		Vector2 h = BodyHalf - new Vector2(0.5f, 0.5f);
		var loader = CollisionLoader.Instance;
		bool Solid(Vector2 p) => loader != null ? loader.IsSolidAtWorld(p) : IsSolidAt(p);
	
		return !Solid(c + new Vector2(-h.X, -h.Y)) && !Solid(c + new Vector2(h.X, -h.Y))
			&& !Solid(c + new Vector2(-h.X,  h.Y)) && !Solid(c + new Vector2(h.X,  h.Y));
	}

	private void StartDrowning()
	{
		// TODO: swim
		if (Inventory.Instance.HasFlippers)
			return;

		ResetBoots();
		EndSwordHold();
		GlobalPosition += new Vector2(0, 2);   // the original nudges him down 2 px as he goes in
		_hazard = Hazard.Drowning;
		_hazardTicks = 0;
	}

	private void UpdateDrowning()
	{
		_hazardTicks++;   // the original counts 80 down to 0; counting up from 0 is the same thing

		if (_hazardTicks >= 80)
		{
			Respawn(0);   // plain deep water doesn't cost any health
			return;
		}

		if (_hazardTicks == 16)
			PlayOneShot(DrownSound);

		if (_hazardTicks > 32)
		{
			_sprite.Visible = false;
			return;
		}

		int frame = _hazardTicks <= 16 ? 0 : 1;
		ShowFrame("dive", frame);
	}

	private void UpdatePit()
	{
		_pitTicks++;

		if ((Engine.GetPhysicsFrames() & 3) != 0)
			return;

		Vector2 probe = GlobalPosition + TerrainProbe;
		Vector2 center = new(
			Mathf.FloorToInt(probe.X / 16f) * 16 + 8,
			Mathf.FloorToInt(probe.Y / 16f) * 16 + 8);

		Vector2 offset = GlobalPosition - center;
		GlobalPosition += new Vector2(offset.X >= 0 ? -1 : 1, offset.Y > 0 ? -1 : 1);

		offset = GlobalPosition - center;
		if (offset.X >= -2 && offset.X <= 1 && offset.Y >= -2 && offset.Y <= 1)
		{
			GlobalPosition += new Vector2(0, 3);
			StartFalling();
		}
	}

	private void StartFalling()
	{
		ResetBoots();
		EndSwordHold();
		_hazard = Hazard.Falling;
		_hazardTicks = 0;
		PlayOneShot(FallSound);
	}

	private void UpdateFalling()
	{
		_hazardTicks++;

		int slot = _hazardTicks >> 4;

		if (slot >= 6)
		{
			Respawn(1);
			return;
		}

		if (slot >= 4)
		{
			_sprite.Visible = false;
			return;
		}

		ShowFrame("falling", Mathf.Min(slot, 2));
	}

	public AudioStreamPlayer PlayOneShot(AudioStream sound) => Sfx.Play(sound);
}
