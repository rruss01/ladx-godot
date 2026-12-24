using Godot;

public partial class Moldorm : MoldormBase
{
	[Export] public AudioStream RoamSound { get; set; }
	[Export] public PackedScene HeartContainerScene { get; set; }

	public override MusicTrack BossMusic => MusicTrack.BossBattle;

	private static readonly int[] SegmentLags = { 12, 24, 36, 46 };
	private static readonly Vector2[] ExplosionOffsets =
	{
		new(0, -8), new(6, -6), new(8, 0), new(6, 6), new(0, 8), new(-6, 6), new(-8, 0), new(-6, -6)
	};

	private const int HistorySize = 128;
	private const int HitFlashTicks = 40;
	private const int AngryTicks = 200;
	private const int AlwaysAngryBelowHealth = 2;
	private const int RoamSoundTicks = 16;
	private const int AngryRoamSoundTicks = 11;
	private const int PushLinkSpeed = 24;
	private const int TailHalf = 10;
	private const int DeathFlashTicks = 96;
	private const int SegmentPopTicks = 32;
	private const int ExplosionTicks = 48;

	private readonly Vector2[] _history = new Vector2[HistorySize];
	private readonly Node2D[] _segments = new Node2D[4];
	private int _head;
	private int _angryTicks;
	private int _roamTicks;
	private int _deathTicks;
	private int _segmentsLeft = 4;
	private bool _dead;

	protected override int SteerEveryTicks => 6;

	public Moldorm()
	{
		MaxHealth = 4;
		ContactDamage = 2;
		HitboxHalf = new Vector2I(10, 10);
	}

	public override void _Ready()
	{
		base._Ready();
		IgnoresSword = true;
		string[] names = { "Body1", "Body2", "Body3", "Tail" };
		for (int i = 0; i < 4; i++)
		{
			_segments[i] = GetNodeOrNull<Node2D>(names[i]);
			if (_segments[i] != null)
				_segments[i].TopLevel = true;
		}
		for (int i = 0; i < HistorySize; i++)
			_history[i] = GlobalPosition;
		PlaceSegments();
	}

	protected override void OnShieldBash() { }

	protected override void OnTouchPlayer() => Player.Hurt(ContactDamage, GlobalPosition, PushLinkSpeed);

	public override void TakeDamage(int amount, Vector2 source)
	{
		if (_dead || amount <= 0)
			return;

		Health -= amount;
		Sfx.Play(HitSound);
		StartFlash(HitFlashTicks);
		_angryTicks = AngryTicks;

		if (Health <= 0)
			StartDeath();
	}

	protected override void Think()
	{
		if (_dead)
		{
			UpdateDeath();
			return;
		}

		CountDownTimers();
		if (_angryTicks > 0)
			_angryTicks--;

		bool angry = Health < AlwaysAngryBelowHealth || _angryTicks > 0;

		Step();
		if (angry)
			Step();

		if (++_roamTicks >= (angry ? AngryRoamSoundTicks : RoamSoundTicks))
		{
			_roamTicks = 0;
			Sfx.Play(RoamSound);
		}

		PlaceSegments();
		CheckTailHit();
	}

	private void Step()
	{
		_head = (_head + 1) % HistorySize;
		_history[_head] = GlobalPosition;
		Crawl();
	}

	private Vector2 SegmentPosition(int index) =>
		_history[(_head - SegmentLags[index] + HistorySize) % HistorySize];

	private void PlaceSegments()
	{
		for (int i = 0; i < 4; i++)
		{
			if (_segments[i] == null)
				continue;
			_segments[i].Visible = i < _segmentsLeft;
			_segments[i].GlobalPosition = SegmentPosition(i);
		}

		if (_segments[3] is AnimatedSprite2D tail)
			tail.Frame = (int)((Engine.GetPhysicsFrames() >> 3) & 1);
	}

	private void CheckTailHit()
	{
		if (FlashTicks > 0 || !Player.TryGetSwordHitbox(out Rect2 sword))
			return;

		Vector2 tail = SegmentPosition(3);
		Rect2 tailBox = new(tail - new Vector2(TailHalf, TailHalf), new Vector2(TailHalf * 2, TailHalf * 2));
		if (!sword.Intersects(tailBox))
			return;

		Player.Charge = 0;
		Player.Charged = false;
		TakeDamage(1, Player.GlobalPosition);
	}

	protected override void ShowHead(int angle)
	{
		if (Sprite != null)
			Sprite.Frame = ((angle >> 1) + 6) & 7;
	}

	private void StartDeath()
	{
		_dead = true;
		_deathTicks = DeathFlashTicks + SegmentPopTicks * 4 + ExplosionTicks;
		Intangible = true;
		Speed = Vector2I.Zero;
		Sfx.Play(DeathSound);
	}

	private void UpdateDeath()
	{
		_deathTicks--;

		if (Sprite != null)
			ShowHurtPalette((_deathTicks & 4) != 0);

		int popPhaseEnd = ExplosionTicks;
		int popPhaseStart = ExplosionTicks + SegmentPopTicks * 4;
		if (_deathTicks < popPhaseStart && _deathTicks >= popPhaseEnd
			&& (_deathTicks - popPhaseEnd) % SegmentPopTicks == 0 && _segmentsLeft > 0)
		{
			_segmentsLeft--;
			Poof(SegmentPosition(_segmentsLeft));
			PlaceSegments();
		}

		if (_deathTicks < ExplosionTicks && (_deathTicks & 3) == 0)
			Poof(GlobalPosition + ExplosionOffsets[(_deathTicks >> 2) & 7]);

		if (_deathTicks == 16 && Sprite != null)
			Sprite.Visible = false;

		if (_deathTicks > 0)
			return;

		DropHeartContainer();
		EmitSignal(SignalName.Killed);
		QueueFree();
		MusicManager.Instance?.BeginAfterBoss();
	}

	private void DropHeartContainer()
	{
		if (HeartContainerScene == null)
			return;

		Vector2 inRoom = GlobalPosition - RoomRect.Position;
		inRoom = new Vector2(Mathf.Clamp(inRoom.X, 16, 128), Mathf.Clamp(inRoom.Y, 16, 96));

		Node2D heart = HeartContainerScene.Instantiate<Node2D>();
		heart.Position = RoomRect.Position + inRoom;
		if (GetParent() is EntitySpawner spawner)
			spawner.Adopt(heart, this);
		else
			GetParent().CallDeferred(Node.MethodName.AddChild, heart);
	}
}
