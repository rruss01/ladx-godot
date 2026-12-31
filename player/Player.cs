using Godot;
using System.Collections.Generic;

public partial class Player : CharacterBody2D
{
	[Export] public ScreenScroller Scroller { get; set; }
	[Export] public Shader PaletteShader { get; set; }
	[Export] public PackedScene ClinkScene { get; set; }
	[Export] public PackedScene DustScene { get; set; }
	[Export] public Material ItemIconMaterial { get; set; }

	[ExportGroup("Terrain")]
	[Export] public Texture2D[] GrassFrames { get; set; }
	[Export] public Texture2D[] BrownGrassFrames { get; set; }
	[Export] public Texture2D RippleFrame { get; set; }

	[ExportGroup("Shadow")]
	[Export] public Texture2D ShadowTexture { get; set; }
	[Export] public Color ShadowColor { get; set; } = new Color(0.06f, 0.06f, 0.1f);

	[ExportGroup("Sword ceremony")]
	[Export] public Vector2 RaisedSwordOffset { get; set; } = new(-4, 0);
	[Export] public Vector2 SwordGleamOffset { get; set; } = new(-4, -8);

	[ExportGroup("SFX")]
	[Export] public AudioStream HurtSound { get; set; }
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
	[Export] public AudioStream TeleportSound { get; set; }

	[ExportGroup("Debug")]
	[Export] public bool ShowSwordHitbox { get; set; } = false;
	[Export] public bool DebugTerrain { get; set; }
	[Export] public bool DebugStates { get; set; }

	[Signal] public delegate void BootsBumpedEventHandler(Vector2 point, bool vertical);

	private AnimatedSprite2D _sprite;
	private SwordSprite _sword;
	private WandSprite _wand;
	private SwordAudio _swordAudio;

	private Vector2I _facing = Vector2I.Down;
	public Vector2I Facing => _facing;

	// Y starts at 8 to fix diagonal jitter
	private Vector2I _subpixel = new Vector2I(0, 8);
	private Vector2I _room;
	private Vector2 _bodyOffset;
	private Vector2 _bodySize;

	public Vector2 SpriteTopLeftOffset { get; set; } = new Vector2(-8, -8);

	public Rect2 BodyRect() => new(GlobalPosition + _bodyOffset, _bodySize);
	public override void _Ready()
	{
		AddToGroup("player");
		CollisionShape2D shape = GetNode<CollisionShape2D>("CollisionShape2D");
		_bodySize = ((RectangleShape2D)shape.Shape).Size;
		_bodyOffset = shape.Position - _bodySize / 2;
		CollisionLayer = PhysicsLayers.Player;
		CollisionMask = PhysicsLayers.World;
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
		_shadow = GroundShadow.AttachTo(this);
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

	public override void _PhysicsProcess(double delta)
	{
		UpdateSwordDebug();

		IsShielding = false;
		_canMove = true;
		UpdateGelCling();
		UpdateButtonEdges();
		UpdatePaletteFlash();
		if (_invincibleTicks > 0) _invincibleTicks--;
		UpdateBoots();
		
		if (IsSideView)
			UpdateSideViewPhysics();
		else
			UpdateAir();

		UpdateTerrain();
		if (CheckGround())
			return;

		UpdateState();
	}

	private void OnRoomChanged(Vector2I room) 
	{
		_room = room;
		_entryPosition = GlobalPosition;
		if (_fallWarping)
		{
			_fallWarping = false;
			ChangeState(PlayerState.Normal);
		}
		bool sideView = MapManager.Instance?.IsSideView(room) ?? false;
		if (sideView != IsSideView)
			SetSideView(sideView);
	}

	private Sprite2D MakeOverlay(Vector2 topLeft)
	{
		Sprite2D s = new() { Centered = false, Position = topLeft, Visible = false };
		AddChild(s);
		return s;
	}

	private string FacingDirection()
	{
		if (_facing.X != 0)
			return "right";
		return _facing.Y < 0 ? "up" : "down";
	}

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

	public void ShowFrame(string animation, int frame)
	{
		_sprite.Animation = animation;
		_sprite.Frame = frame;
		_sprite.Pause();
		_sprite.FlipH = false;
	}

	private string PoseOr(string animation, string fallback) =>
		_sprite.SpriteFrames.HasAnimation(animation) ? animation : fallback;

	private void SpawnFx(PackedScene scene, Vector2 topLeft)
	{
		if (scene == null) return;
		Node2D fx = scene.Instantiate<Node2D>();
		GetParent().AddChild(fx);
		GetParent().MoveChild(fx, GetIndex());
		fx.GlobalPosition = topLeft.Round();
	}

	public AudioStreamPlayer PlayOneShot(AudioStream sound) => Sfx.Play(sound);
}
