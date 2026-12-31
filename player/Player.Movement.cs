using Godot;

public partial class Player
{
	private const int StraightSpeed = 16; // $10
	private const int DiagonalSpeed = 12; // $0C
	private const int PushHoldTicks = 3;

	private bool _canMove = true;
	private int _pushTicks;
	public bool IsPushing => _pushTicks > 0 && State == PlayerState.Normal && !InAir;
	public Vector2 FrontProbe => SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);

	public void LockMovement() => _canMove = false;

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

	private DPad ReadDpad()
	{
		return new DPad(
			Right: Input.IsActionPressed("ui_right"),
			Left: Input.IsActionPressed("ui_left"),
			Up: Input.IsActionPressed("ui_up"),
			Down: Input.IsActionPressed("ui_down")
		);
	}

	private void UpdateMovement()
	{
		if (IsSideView)
		{
			UpdateSideMovement();
			return;
		}
		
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
		else if (IsDashing)
		{
			speed = _facing * DashSpeed;
		}
		else if (!dpad.Opposing)
		{
			int s = (dpad.X != 0 && dpad.Y != 0) ? DiagonalSpeed : StraightSpeed;
			speed = new Vector2I(dpad.X * s, dpad.Y * s);
		}

		if ((_terrainSlowed || IsShielding) && (Engine.GetPhysicsFrames() & 3) == 0)
			speed = Vector2I.Zero;

		if (GelSlowsThisTick())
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

		if (blocked && !InAir)
			TryUnlockDoor();
		else
			ResetUnlockPush();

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

		if (IsPoking)
			_sword.ShowPose(_facing, 2);
		else if (SwordForward)
		{
			bool glow = Charged && (Engine.GetPhysicsFrames() & 4) != 0;
			_sword.ShowPose(_facing, glow ? _sword.GlowPose : _sword.HoldPose);
			switch (FacingDirection())
			{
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
		else
			_sword.HideSword();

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

		if (IsPoking)
		{
			_sprite.Animation = "attack-" + FacingDirection();
			_sprite.Frame = 2;
			_sprite.Pause();
			_sprite.FlipH = _facing.X < 0;
		}

		_sprite.SpeedScale = !bootsActive ? 1f : (!IsDashing && dpad.Count > 0) ? 3f : 2f;
	}

	private bool MoveAxis(Vector2 motion)
	{
		KinematicCollision2D hit = MoveAndCollide(motion);
		if (hit != null)
			TryCornerNudge(motion);

		GlobalPosition = GlobalPosition.Round();
		return hit != null && hit.GetNormal().Dot(_facing) < 0;
	}

	private void TryCornerNudge(Vector2 motion)
	{
		Vector2I dir = new(Mathf.Sign(motion.X), Mathf.Sign(motion.Y));
		int i = SwordHitbox.DirectionIndex(dir);
		Vector2[] p = PlayerTables.NudgePoints[i];
		Vector2 side = (p[1] - p[0]).Sign();

		bool first = IsSolidAt(GlobalPosition + p[0]);
		bool second = IsSolidAt(GlobalPosition + p[1]);
		if (first && second) return;
		if (first != second)
		{
			MoveAndCollide(first ? side : -side);
			return;
		}

		Vector2[] c = PlayerTables.CornerPoints[i];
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

	public bool IsSolidAt(Vector2 point)
	{
		var query = new PhysicsPointQueryParameters2D
		{
			Position = point,
			CollisionMask = CollisionMask,
			CollideWithBodies = true,
			CollideWithAreas = false,
			Exclude = new Godot.Collections.Array<Rid> { GetRid() }
		};
		return GetWorld2D().DirectSpaceState.IntersectPoint(query, 1).Count > 0;
	}

	private bool BodyFreeAt(Vector2 pos)
	{
		Vector2 c = pos + PlayerTables.BodyCenter;
		Vector2 h = PlayerTables.BodyHalf - new Vector2(0.5f, 0.5f);
		var loader = CollisionLoader.Instance;
		bool Solid(Vector2 p) => loader != null ? loader.IsSolidAtWorld(p) : IsSolidAt(p);

		return !Solid(c + new Vector2(-h.X, -h.Y)) && !Solid(c + new Vector2(h.X, -h.Y))
			&& !Solid(c + new Vector2(-h.X,  h.Y)) && !Solid(c + new Vector2(h.X,  h.Y));
	}

	private (Vector2 a, Vector2 b) LeadingPoints()
	{
		Vector2 f = new(_facing.X, _facing.Y);
		Vector2 c = GlobalPosition + PlayerTables.BodyCenter;
		Vector2 lead = c + new Vector2(f.X * (PlayerTables.BodyHalf.X + 0.5f), f.Y * (PlayerTables.BodyHalf.Y + 0.5f));
		Vector2 spread = new(Mathf.Abs(f.Y) * (PlayerTables.BodyHalf.X - 1.5f),
							 Mathf.Abs(f.X) * (PlayerTables.BodyHalf.Y - 1.5f));
		return (lead + spread, lead - spread);
	}

	private bool HitWallHeadOn()
	{
		var (a, b) = LeadingPoints();
		return IsSolidAt(a) && IsSolidAt(b);
	}
}
