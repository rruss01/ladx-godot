using Godot;

public partial class Player
{
	// --- Pegasus Boots ---
	private const int MaxBootsCharge = 32;
	private const int DashSpeed = 32;
	public int BootsCharge { get; private set; }
	public bool IsDashing { get; private set; }
	private bool _bootsHeld;
	public bool SwordForward => SwordOut || (IsDashing && IsSwordEquipped());
	public void StartDash() => IsDashing = true;
	private static readonly Vector2 DustOffset = new(-8, -2);

	// -- Pegasus Boots bounce --
	private const int BounceVelocity = 24;
	private const int BounceSpeed = DashSpeed / 4;
	private const int BounceScreenShakeFrames = 32;
	public bool IsBouncing { get; private set; }
	private Vector2I _bounceSpeed;

	public void ChargeBoots()
	{
		_bootsHeld = true;
		if (IsDashing || InAir) return;
		if (++BootsCharge < MaxBootsCharge) return;
		IsDashing = true;
		EndSwordHold();
	}

	public void ResetBoots()
	{
		if (!IsDashing && BootsCharge == 0) return;
		IsDashing = false;
		if (!SwordOut) _sword.HideSword();
		BootsCharge = 0;
		_sprite.SpeedScale = 1f;
	}

	private void UpdateBoots()
	{
		if (!_bootsHeld) ResetBoots();
		_bootsHeld = false;

		if ((BootsCharge > 0 || IsDashing) && !InAir && (Engine.GetPhysicsFrames() & 7) == 0)
		{
			PlayOneShot(_terrain == TerrainType.ShallowWater ? WadeSound : BootsSound);
			if (_terrain != TerrainType.ShallowWater)
				SpawnFx(DustScene, GlobalPosition + DustOffset);
		}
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
}
