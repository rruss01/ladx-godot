using Godot;
using System.Collections.Generic;

public partial class RollingBonesBar : Enemy
{
	[Export] public AudioStream RollSound { get; set; }
	[Export] public AudioStream BumpSound { get; set; }

	private enum BarState { Resting, Rolling, Slowing }

	private const int Segments = 6;
	private const int SegmentHeight = 16;
	private const int TopInRoom = 16;
	private const int RollSoundTicks = 9;
	private const int SlowEveryMask = 7;
	private const int CrumbleEveryTicks = 3;
	private const int ShakeTicks = 32;

	private BarState _state = BarState.Resting;
	private readonly List<Node2D> _segments = new();
	private int _soundTicks;
	private int _crumbleTicks;
	private RollingBones _boss;

	protected override void UpdateSpriteHeight() { }

	public RollingBonesBar()
	{
		ContactDamage = 1;
		HitboxHalf = new Vector2I(6, 48);
	}

	public override void _Ready()
	{
		base._Ready();
		IgnoresSword = true;

		float top = RoomRect.Position.Y + TopInRoom;
		GlobalPosition = new Vector2(GlobalPosition.X, top + Segments * SegmentHeight / 2);

		if (Sprite == null)
			return;
		_segments.Add(Sprite);
		for (int i = 1; i < Segments; i++)
		{
			Node2D copy = (Node2D)Sprite.Duplicate();
			AddChild(copy);
			_segments.Add(copy);
		}
		for (int i = 0; i < Segments; i++)
			_segments[i].Position = new Vector2(0, (i - Segments / 2 + 0.5f) * SegmentHeight);
	}

	protected override void OnShieldBash() { }

	public void Kick(int speedX)
	{
		Speed = new Vector2I(speedX, 0);
		_state = BarState.Rolling;
	}

	protected override void Think()
	{
		_boss ??= FindBoss();
		if (_boss == null || !IsInstanceValid(_boss))
		{
			Crumble();
			return;
		}
		if (_boss.IsDying || _boss.IsDefeated)
			return;

		bool hitWall = Move(Speed);
		Animate();

		switch (_state)
		{
			case BarState.Rolling:
				if (hitWall)
				{
					Speed = new Vector2I(-(Speed.X >> 1), 0);
					if (GetViewport().GetCamera2D() is ScreenScroller cam)
						cam.Shake(ShakeTicks, false);
					Sfx.Play(BumpSound);
					_state = BarState.Slowing;
				}
				if (++_soundTicks >= RollSoundTicks)
				{
					_soundTicks = 0;
					Sfx.Play(RollSound);
				}
				break;

			case BarState.Slowing:
				if ((Engine.GetPhysicsFrames() & SlowEveryMask) != 0)
					break;
				if (Speed.X == 0)
					_state = BarState.Resting;
				else
					Speed = new Vector2I(Speed.X - Mathf.Sign(Speed.X), 0);
				break;
		}
	}

	private RollingBones FindBoss()
	{
		foreach (Enemy e in RoomMates())
			if (e is RollingBones boss)
				return boss;
		return null;
	}

	private void Animate()
	{
		int speed = Mathf.Abs(Speed.X);
		if (speed == 0)
			return;

		int mask = speed >= 8 ? 4 : speed >= 4 ? 8 : speed >= 2 ? 16 : 32;
		int frame = (Engine.GetPhysicsFrames() & (ulong)mask) != 0 ? 1 : 0;
		foreach (Node2D segment in _segments)
			if (segment is AnimatedSprite2D sprite)
				sprite.Frame = frame;
	}

	private void Crumble()
	{
		Intangible = true;
		if (++_crumbleTicks < CrumbleEveryTicks)
			return;
		_crumbleTicks = 0;

		if (_segments.Count == 0)
		{
			EmitSignal(SignalName.Killed);
			QueueFree();
			return;
		}

		Node2D bottom = _segments[^1];
		_segments.RemoveAt(_segments.Count - 1);
		Poof(bottom.GlobalPosition);
		bottom.Visible = false;
	}
}
