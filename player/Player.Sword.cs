using Godot;

public partial class Player
{
	private const int SwordReach = 12;
	private int _swingFrame = -1; // -1 = not swinging
	private int _spinCounter = 0; // 0 = not spinning. Counts down from 32
	public bool IsSpinning => _spinCounter > 0;
	public int Charge { get; set; } = 0;
	public bool Charged { get; set; }
	public bool SwordOut { get; private set; }
	private bool IsSwordEquipped() =>
		Inventory.Instance.GetEquipped(ItemButton.A) is Swingable ||
		Inventory.Instance.GetEquipped(ItemButton.B) is Swingable;

	private Node2D _swordDebug;
	private Vector2 _lastSlashProbe;
	private ulong _lastSlashFrame;

	// -- Sword Poke --
	private const int PokeBlockedTicks = 12; // $0C
	private const int PokeDuration = 12;
	private int _blockedTicks, _pokeTicks, _pokeFrames;
	private bool IsPoking => _pokeFrames > 0;

	public void StartSwing(bool chargeable, ItemButton button)
	{
		ChangeState(PlayerState.Swinging);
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
		if (_swingFrame >= PlayerTables.SwordSwingSteps[0] + PlayerTables.SwordSwingSteps[1])
			pose = 2;
		else if (_swingFrame >= PlayerTables.SwordSwingSteps[0])
			pose = 1;

		_sprite.Animation = "attack-" + FacingDirection();
		_sprite.Frame = pose;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;
		_sword.ShowPose(_facing, pose);
		ProbeSword();

		_swingFrame++;
		if (_swingFrame >= PlayerTables.SwordSwingFrames)
			ChangeState(PlayerState.Normal);
	}

	public void EndSwordHold()
	{
		Charge = 0;
		Charged = false;
		SwordOut = false;
		_sword.HideSword();
	}

	public void PlayChargedSound() => _swordAudio.PlayCharged();

	public void StartSpin()
	{
		if (State != PlayerState.Normal)
			return;

		ChangeState(PlayerState.Spinning);
		BeginSpinMotion();
	}

	private void UpdateSpinning()
	{
		if (!StepSpin())
			ChangeState(PlayerState.Normal);
	}

	private void BeginSpinMotion()
	{
		_spinCounter = SpinAttack.StartCounter;
		_swordAudio.PlaySpinAttack();
	}

	private void StopSpinMotion()
	{
		if (_spinCounter == 0)
			return;
		_spinCounter = 0;
		_sword.HideSword();
	}

	private bool StepSpin()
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
			return false;
		}
		return true;
	}

	private void UpdateSwordPoke(DPad dpad, bool blocked)
	{
		if (IsDashing && SwordForward) return;

		if (IsPoking)
		{
			Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);
			if (_pokeFrames == PokeDuration)
			{
				Charge = 0; Charged = false;
				if (!SlashAt(probe) && IsSolidAt(probe))
				{
					_sword.ShowPose(_facing, 2);
					Clink(probe);
				}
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

	private void Clink(Vector2 probe)
	{
		InteractiveTiles tiles = InteractiveTiles.Instance;
		bool hollow = tiles != null && (tiles.CanInteract(probe, Interaction.Bomb)
			|| tiles.CanInteract(probe, Interaction.Unlock)
			|| tiles.CanInteract(probe, Interaction.BossUnlock));

		if (hollow) _swordAudio.PlayHollowClink();
		else _swordAudio.PlayClink();

		SpawnFx(ClinkScene, _sword.TipGlobal(_facing) - new Vector2(8, 8));
	}

	private int SwordState()
	{
		if (IsPoking) return SwordHitbox.StateSwingMiddle;

		if (_swingFrame >= 0)
		{
			if (_swingFrame < PlayerTables.SwordSwingSteps[0]) return SwordHitbox.StateDraw;
			if (_swingFrame < PlayerTables.SwordSwingSteps[0] + PlayerTables.SwordSwingSteps[1]) return SwordHitbox.StateSwingStart;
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

	private void ProbeSword()
	{
		Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);
		SlashAt(probe);
	}

	private bool SlashAt(Vector2 probe)
	{
		_lastSlashProbe = probe;
		_lastSlashFrame = Engine.GetPhysicsFrames();
		return InteractiveTiles.Instance?.TryInteract(probe, Interaction.Slash) == true;
	}

	private void UpdateSwordDebug()
	{
		_swordDebug.Visible = ShowSwordHitbox;
		if (ShowSwordHitbox) _swordDebug.QueueRedraw();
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
}
