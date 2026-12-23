using Godot;

public partial class Player
{
	// --- Roc's Feather ---
	private const int JumpVelocity = 32; // $20
	private const int Gravity = 2;
	private int _z, _vz, _airTicks;
	private Vector2 _spriteBase, _swordBase, _wandBase;
	public bool InAir { get; private set; }
	public float Height => _z / 16f;

	// --- Shadow ---
	private static readonly Vector2 ShadowCenter = new(0, 6.5f);
	private Node2D _shadow;

	// --- Ledges ---
	private const int LedgePushTicks = 12;
	private const int LedgeHopVelocity = 28;
	private const int LedgeHopSpeed = 16;
	private int _ledgePushTicks;
	private Vector2I _hopVelocity;

	public void StartAir(int vz, bool jumpSound = false)
	{
		if (InAir) return;
		if (jumpSound) PlayOneShot(JumpSound);

		InAir = true;
		_z = 0;
		_vz = vz;
		_airTicks = 0;
	}

	private void UpdateAir()
	{
		if (!InAir) { return; }

		_airTicks++;
		_z += _vz;
		_vz -= Gravity;

		if (_z <= 0)
		{
			_z = 0;
			InAir = false;

			bool wasBouncing = IsBouncing;
			IsBouncing = false;

			if (!wasBouncing)
				PlayOneShot(LandSound);
		}
		ApplySpriteOffset();
	}

	private bool ShowJumpPose()
	{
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

	private void ApplySpriteOffset()
	{
		_shadow.Visible = InAir && !IsSideView;
		Vector2 lift = new Vector2(0, -Mathf.Round(_z / 16f));
		Vector2 sink = new(0, Sink);
		_sprite.Offset = _spriteBase + lift + sink;
		_sword.Offset = _swordBase + lift + sink;
		_wand.Offset = _wandBase + lift + sink;
	}

	private void DrawShadow()
	{
		if (ShadowTexture != null)
		{
			_shadow.DrawTexture(ShadowTexture, -ShadowTexture.GetSize() / 2);
			return;
		}

		float top = -PlayerTables.ShadowRows.Length / 2f;
		for (int y = 0; y < PlayerTables.ShadowRows.Length; y++)
			for (int x = 0; x < PlayerTables.ShadowRows[y].Length; x++)
				if (PlayerTables.ShadowRows[y][x] == '#')
					_shadow.DrawRect(new Rect2(x - PlayerTables.ShadowRows[y].Length / 2f, top + y, 1, 1), ShadowColor);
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

	// Either leading point on a ledge that hops the way Link faces.
	private bool LedgeAhead()
	{
		var (a, b) = LeadingPoints();
		return TerrainMap.HopDirection(TerrainMap.Instance.At(a)) == _facing
			|| TerrainMap.HopDirection(TerrainMap.Instance.At(b)) == _facing;
	}

	private void StartDirectionalHop()
	{
		ChangeState(PlayerState.LedgeHopping);
		ResetBoots();
		_ledgePushTicks = 0;
		_pushTicks = 0;
		_hopVelocity = _facing * LedgeHopSpeed;
		StartAir(LedgeHopVelocity);
		PlayOneShot(LedgeHopSound);
	}

	private bool TryLedgeHop(DPad dpad)
	{
		if (InAir || dpad.Y <= 0 || TerrainMap.Instance == null)
			return false;

		foreach (Vector2 offset in PlayerTables.LedgeProbes)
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
		ChangeState(PlayerState.LedgeHopping);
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

	private void UpdateLedgeHop()
	{
		if (!InAir)
		{
			ReturnToNormalNow();
			return;
		}

		if (_hopVelocity == Vector2I.Zero) return;   // the downward drop falls in place

		_subpixel += _hopVelocity;
		Vector2I whole = new(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new(_subpixel.X & 15, _subpixel.Y & 15);
		GlobalPosition += whole;
		ShowJumpPose();
	}

	private void FinishLedgeHop()
	{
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
}
