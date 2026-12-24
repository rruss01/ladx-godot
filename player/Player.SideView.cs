using Godot;
using System;

public partial class Player
{
	private const int LadderSpeedX = 8;
	private const int LadderSpeedY = 16;
	private const int SideWalkSpeed = 16;
	private const int SideMaxFallSpeed = 64;
	private const int SideJumpStanding = 22;
	private const int SideJumpMoving = 24;

	private bool _isClimbing;
	private Vector2 BodyMiddle => GlobalPosition + PlayerTables.BodyCenter;
	private Vector2 InsideFeet => BodyMiddle + new Vector2(0, PlayerTables.BodyHalf.Y - 0.5f);
	private Vector2 BelowFeet => BodyMiddle + new Vector2(0, PlayerTables.BodyHalf.Y + 0.5f);

	private static bool IsLadderAt(Vector2 point) => 
		TerrainMap.Instance.At(point) == TerrainType.Ladder;
	private bool OnLadderTop()
	{
		Vector2 below = BelowFeet;
		float bottom = BodyMiddle.Y + PlayerTables.BodyHalf.Y;
		return IsLadderAt(below) && !IsLadderAt(below - new Vector2(0, 16)) 
			&& Mathf.IsEqualApprox(bottom, CellTop(below.Y));
	}

	private static int CellTop(float y) => Mathf.FloorToInt(y / 16f) * 16;
	private Vector2I _sideSpeed;

	private bool IsStandingSide() => 
		TestMove(GlobalTransform, Vector2.Down) || (!_isClimbing && OnLadderTop());

	private ItemButton _jumpButton;

	private bool JumpHeld() => Input.IsActionPressed(_jumpButton == ItemButton.B ?
		"button_b" : "button_a");

	public void StartSideJump(ItemButton button)
	{
		if (InAir)
			return;

		_isClimbing = false;
		_jumpButton = button;
		_sideSpeed.Y = -(ReadDpad().X != 0 ? SideJumpMoving : SideJumpStanding);
		InAir = true;
		_airTicks = 0;
		if (_facing.Y != 0)
			_facing = Vector2I.Right;
		PlayOneShot(JumpSound);
	}

	public bool IsStomping => IsSideView && InAir && _sideSpeed.Y >= 0;
	public bool IsSideView { get; private set; }

	private void SetSideView(bool on)
	{
		IsSideView = on;
		_subpixel = Vector2I.Zero;
		_z = 0;
		_vz = 0;
		InAir = false;

		_isClimbing = on && IsLadderAt(BodyMiddle);
		if (_isClimbing)
			_facing = Vector2I.Up;
		else if (on && _facing.Y != 0)
			_facing = Vector2I.Right;
			
		ApplySpriteOffset();
	}

	public void BounceOffEnemy()
	{
		_sideSpeed.Y = -16;
		InAir = true;
	}

	private void UpdateSideViewPhysics()
	{
		if (_isClimbing || IsGettingItem)
			return;

		if (_sideSpeed.Y >= 0 && IsStandingSide())
		{
			_sideSpeed.Y = 0;
			if (InAir)
			{
				InAir = false;
				if (IsBouncing)
					IsBouncing = false;
				else
					PlayOneShot(LandSound);
			}
		}
		else
		{
			InAir = true;
			_airTicks++;
			if (_sideSpeed.Y < SideMaxFallSpeed)
			{
				_sideSpeed.Y++;
				if (_sideSpeed.Y < 0 && !JumpHeld())
					_sideSpeed.Y++;
			}
		}

		if (!InAir && State != PlayerState.Normal)
			_sideSpeed.X = 0;

		MoveSide(_sideSpeed);
	}

	private void MoveSide(Vector2I speed)
	{
		_subpixel += speed;
		Vector2I whole = new(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new(_subpixel.X & 15, _subpixel.Y & 15);

		if (whole.X != 0 && MoveAndCollide(new Vector2(whole.X, 0)) != null)
		{
			_sideSpeed.X = 0;
			if (IsDashing && !InAir)
				StartSideBounce();
		}

		int step = Mathf.Sign(whole.Y);

		for (int i = 0; i < Mathf.Abs(whole.Y); i++)
		{
			if (step > 0 && !_isClimbing && OnLadderTop())
			{
				_sideSpeed.Y = 0;
				break;
			}
			if (MoveAndCollide(new Vector2(0, step)) != null)
			{
				_sideSpeed.Y = 0;
				break;
			}
		}

		GlobalPosition = GlobalPosition.Round();
	}

	private void UpdateSideMovement()
	{
		DPad dpad = ReadDpad();

		if (_isClimbing)
		{
			UpdateClimbing(dpad);
			return;
		}

		bool grabUp = dpad.Up && IsLadderAt(BodyMiddle);
		bool grabDown = dpad.Down && !InAir && IsLadderAt(BelowFeet);

		if (grabUp || grabDown)
		{
			_isClimbing = true;
			InAir = false;
			_sideSpeed = Vector2I.Zero;
			_facing = Vector2I.Up;
			UpdateClimbing(dpad);
			return;
		}
		if (_knockbackTicks > 0)
		{
			_knockbackTicks--;
			_sideSpeed.X = _knockback.X;
		}
		else if (IsBouncing) {} // intentionally blank
		else if (IsDashing)
		{
			if (!InAir)
				_sideSpeed.X = _facing.X * DashSpeed;
		}
		else
		{
			int target = dpad.Opposing ? 0 : dpad.X * SideWalkSpeed;
			if (!InAir)
				_sideSpeed.X = target;
			else if (dpad.X != 0 && _sideSpeed.X != target)
				_sideSpeed.X += Mathf.Sign(target - _sideSpeed.X);
		}
		
		bool bootsActive = BootsCharge > 0 || IsDashing;
		_sprite.SpeedScale = !bootsActive ? 1f : (!IsDashing && dpad.Count > 0) ? 3f : 2f;
		
		if (dpad.X != 0 && !dpad.Opposing && !SwordOut && !IsDashing)
			_facing = new Vector2I(dpad.X, 0);
		else if (_facing.Y != 0)
			_facing = Vector2I.Right;

		if (InAir && ShowSideJumpPose())
			return;

		_sprite.Play((dpad.X != 0 ? "walk" : "idle") + "-right");
		_sprite.FlipH = _facing.X < 0;
	}

	private bool ShowSideJumpPose()
	{
		const string animation = "jump-right";
		if (SwordOut || IsBouncing)
			return false;

		int frame = _sideSpeed.Y < -8 ? 0 : _sideSpeed.Y <= 8 ? 1 : 2;
		frame = Mathf.Min(frame, _sprite.SpriteFrames.GetFrameCount(animation) - 1);

		_sprite.Animation = animation;
		_sprite.Frame = frame;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;
		return true;
	}

	private void StartSideBounce()
	{
		StartBounce();
		_z = 0;
		_vz = 0;
		_sideSpeed = new Vector2I(_bounceSpeed.X, -BounceVelocity);
		ApplySpriteOffset();
	}

	private void UpdateClimbing(DPad dpad)
	{
		Vector2I speed = dpad.Opposing ? Vector2I.Zero : new Vector2I(dpad.X * LadderSpeedX, dpad.Y * LadderSpeedY);
		MoveSide(speed);

		if (!IsLadderAt(BodyMiddle))
		{
			if (dpad.Up && IsLadderAt(InsideFeet))
			{
				GlobalPosition = new Vector2(GlobalPosition.X,
					CellTop(InsideFeet.Y) - PlayerTables.BodyCenter.Y - PlayerTables.BodyHalf.Y);
				_subpixel.Y = 0;
				LeaveLadder(dpad);
				return;
			}
			if (!IsLadderAt(InsideFeet))
			{
				LeaveLadder(dpad);
				return;
			}
		}

		if (dpad.X != 0 && dpad.Y == 0 && TestMove(GlobalTransform, Vector2.Down))
		{
			LeaveLadder(dpad);
			return;
		}

		_facing = Vector2I.Up;
		_sprite.Animation = "walk-up";
		_sprite.FlipH = false;
		if (dpad.Count > 0)
			_sprite.Play();
		else
			_sprite.Pause();
	}

	private void LeaveLadder(DPad dpad)
	{
		_isClimbing = false;
		_sideSpeed = Vector2I.Zero;
		_facing = dpad.X < 0 ? Vector2I.Left : Vector2I.Right;
	}
}
