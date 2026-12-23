using Godot;

public partial class Player
{
	// --- Terrain ---
	private static readonly Vector2 TerrainProbe = new(0, 4);
	private static readonly Vector2 GrassOverlayPos = new(-9, 0);
	private static readonly Vector2 RippleOverlayPos = new(-8, 4);
	private const float ShallowWaterSink = 2f;
	public float Sink => _terrain == TerrainType.ShallowWater ? ShallowWaterSink : 0f;
	private TerrainType _terrain = TerrainType.Floor;
	private bool _terrainSlowed;
	private bool _fallWarping;
	private int _steps = 7;   // the original's wConsecutiveStepsCount: +1 per tick with a direction held
	private Sprite2D _grassFx, _rippleFx;

	// --- Hazards ---
	private Vector2 _entryPosition; // wLinkMapEntryPosition
	private const int PitMaxSlipping = 24;
	private int _pitTicks;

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

	private bool CheckGround()
	{
		if (IsSideView || State is PlayerState.Falling or PlayerState.Drowning
			or PlayerState.GettingItem or PlayerState.SwordCeremony)
			return false;

		if (_terrain == TerrainType.Pit)
			UpdatePit();
		else
			_pitTicks = 0;

		if (!IsInHazard && _terrain == TerrainType.DeepWater)
			StartDrowning();

		if (!IsInHazard)
			TryLedgeHop(ReadDpad());

		return IsInHazard;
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
		ChangeState(PlayerState.Falling);
		PlayOneShot(FallSound);
	}

	private void UpdateFalling()
	{
		int slot = _stateTicks >> 4;

		if (_fallWarping)
			return;
		
		if (slot >= 6)
		{
			if (!TryFallWarp())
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

	private bool TryFallWarp()
	{
		WarpData warp = WarpManager.Instance?.FallWarpFor(_room);
		if (warp == null || MapManager.Instance == null)
			return false;

		_fallWarping = true;
		MapManager.Instance.GoTo(warp.DestinationMap, warp.DestinationRoom, 
			warp.DestinationScreenPosition, warp.Sound, silent: true);
		return true;
	}

	private void StartDrowning()
	{
		// TODO: swim
		if (Inventory.Instance.HasFlippers)
			return;

		GlobalPosition += new Vector2(0, 2);   // the original nudges him down 2 px as he goes in
		ChangeState(PlayerState.Drowning);
	}

	private void UpdateDrowning()
	{
		// the original counts 80 down to 0; counting up from 0 is the same thing
		if (_stateTicks >= 80)
		{
			Respawn(0);   // plain deep water doesn't cost any health
			return;
		}

		if (_stateTicks == 16)
			PlayOneShot(DrownSound);

		if (_stateTicks > 32)
		{
			_sprite.Visible = false;
			return;
		}

		int frame = _stateTicks <= 16 ? 0 : 1;
		ShowFrame("dive", frame);
	}

	private void Respawn(int damage)
	{
		GlobalPosition = _entryPosition;
		_subpixel = new Vector2I(0, 8);
		_pitTicks = 0;
		ChangeState(PlayerState.Normal);

		if (damage > 0)
			Inventory.Instance.TakeDamage(damage);

		StartHurtFlash(64);
	}
}
