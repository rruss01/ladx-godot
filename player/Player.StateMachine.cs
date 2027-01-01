using Godot;

public enum PlayerState
{
	Normal,
	Swinging,
	Spinning,
	UsingItem,
	Shoveling,
	Lifting,
	GettingItem,
	SwordCeremony,
	LedgeHopping,
	Falling,
	Drowning,
	Teleporting,
	PlayingInstrument
}

public partial class Player
{
	public PlayerState State { get; private set; } = PlayerState.Normal;
	private int _stateTicks;

	public bool IsGettingItem => State is PlayerState.GettingItem or PlayerState.SwordCeremony;
	public bool IsInHazard => State is PlayerState.Falling or PlayerState.Drowning;
	public bool IsLedgeHopping => State == PlayerState.LedgeHopping;
	public bool IsUsingItem => State == PlayerState.UsingItem;
	public bool IsShoveling => State == PlayerState.Shoveling;

	private void ChangeState(PlayerState next)
	{
		PlayerState previous = State;
		ExitState(previous, next);

		State = next;
		_stateTicks = 0;

		EnterState(next, previous);

		if (DebugStates)
			GD.Print($"[{Engine.GetPhysicsFrames()}] Player: {previous} -> {next}");
	}

	private void EnterState(PlayerState state, PlayerState from)
	{
		switch (state)
		{
			case PlayerState.GettingItem:
				EndSwordHold();
				break;

			case PlayerState.SwordCeremony:
				_facing = Vector2I.Down;
				break;

			case PlayerState.Falling:
			case PlayerState.Drowning:
				ResetBoots();
				EndSwordHold();
				break;
		}
	}

	private void ExitState(PlayerState state, PlayerState to)
	{
		switch (state)
		{
			case PlayerState.Swinging:
				_swingFrame = -1;
				if (!SwordOut)
					_sword.HideSword();
				break;

			case PlayerState.Spinning:
				StopSpinMotion();
				break;

			case PlayerState.UsingItem:
				_itemPoseTicks = 0;
				_onPoseTick = null;
				_wand.HideWand();
				_usesWand = false;
				break;

			case PlayerState.Shoveling:
				_shovelTicks = 0;
				_onShovelTick = null;
				break;

			case PlayerState.GettingItem:
				_getItemTick = 0;
				_getItemBoxOpen = false;
				if (to != PlayerState.SwordCeremony &&
					to != PlayerState.PlayingInstrument)
					DropHeldIcon();
				break;

			case PlayerState.SwordCeremony:
				StopSpinMotion();
				DropHeldIcon();
				break;

			case PlayerState.LedgeHopping:
				FinishLedgeHop();
				break;

			case PlayerState.Falling:
			case PlayerState.Drowning:
				_sprite.Visible = true;
				_sprite.Scale = Vector2.One;
				break;
			case PlayerState.PlayingInstrument:
				DropHeldIcon();
				break;
		}
	}

	private void UpdateState()
	{
		_stateTicks++;

		switch (State)
		{
			case PlayerState.Normal:        UpdateNormal(); break;
			case PlayerState.Swinging:      UpdateSwing(); break;
			case PlayerState.Spinning:      UpdateSpinning(); break;
			case PlayerState.UsingItem:     UpdateItemPose(); break;
			case PlayerState.Shoveling:     UpdateShovel(); break;
			case PlayerState.Lifting:       UpdateLifting(); break;
			case PlayerState.GettingItem:   UpdateGetItem(); break;
			case PlayerState.SwordCeremony: UpdateSwordCeremony(); break;
			case PlayerState.LedgeHopping:  UpdateLedgeHop(); break;
			case PlayerState.Falling:       UpdateFalling(); break;
			case PlayerState.Drowning:      UpdateDrowning(); break;
			case PlayerState.Teleporting:   UpdateTeleporting(); break;
			case PlayerState.PlayingInstrument: UpdatePlayingInstrument(); break;
		}
	}

	private void ReturnToNormalNow()
	{
		ChangeState(PlayerState.Normal);
		UpdateNormal();
	}

	private void UpdateNormal()
	{
		if (TryThrow())
			return;

		if (TryOpenChest())
			return;
		if (TryRead())
			return;

		if (_isClimbing)
		{
			UpdateMovement();
			return;
		}

		if (_gelClinging)
		{
			if (_canMove)
				UpdateMovement();
			return;
		}

		if (!IsCarrying)
		{
			if (TryOpenChest())
				return;

			foreach (ItemButton button in Buttons)
			{
				if (!Input.IsActionJustPressed(ActionFor(button)))
					continue;
				Inventory.Instance.GetEquipped(button)?.OnPress(this, button);
				if (State != PlayerState.Normal)
					return;
			}
		}

		foreach (ItemButton button in Buttons)
			if (Input.IsActionPressed(ActionFor(button)))
				Inventory.Instance.GetEquipped(button)?.OnHeld(this, button);

		if (State != PlayerState.Normal || !_canMove)
			return;

		UpdateMovement();
	}
}
