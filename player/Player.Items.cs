using Godot;

public partial class Player
{
	// buttons; input handling
	private static readonly ItemButton[] Buttons = { ItemButton.B, ItemButton.A };
	private static string ActionFor(ItemButton b) => b == ItemButton.B ? "button_b" : "button_a";
	public ItemButton SwordButton { get; private set; }
	private readonly bool[] _wasHeld = new bool[2];

	// --- Item pose ---
	private int _itemPoseTicks;
	private System.Action<int> _onPoseTick;
	private bool _usesWand;

	// --- Shovel ---
	private int _shovelTicks, _shovelTotal;
	private System.Action<int> _onShovelTick;

	// --- Shield ---
	public bool IsShielding { get; private set; }
	public void RaiseShield() => IsShielding = true;
	public bool Blocks(Vector2I projectileDir) => IsShielding && Facing == -projectileDir;
	private bool IsShieldEquipped() =>
		Inventory.Instance.GetEquipped(ItemButton.A) is ItemShield ||
		Inventory.Instance.GetEquipped(ItemButton.B) is ItemShield;

	// --- Power bracelet ---
	private CarriedObject _carried;
	private ItemButton _carryButton;
	private AudioStream _throwSound;
	public bool IsCarrying => _carried != null && IsInstanceValid(_carried);
	public int PullProgress { get; private set; }
	public int AdvancePull() => ++PullProgress;
	public void ResetPull() => PullProgress = 0;

	private void UpdateButtonEdges()
	{
		foreach (ItemButton button in Buttons)
		{
			bool held = Input.IsActionPressed(ActionFor(button));
			if (_wasHeld[(int)button] && !held)
			{
				Inventory.Instance.GetEquipped(button)?.OnRelease(this, button);
				if (button == SwordButton && SwordOut)
					EndSwordHold();
			}
			_wasHeld[(int)button] = held;
		}
	}

	public void BeginItemPose(int ticks, System.Action<int> onTick = null, bool showWand = false)
	{
		ChangeState(PlayerState.UsingItem);
		_itemPoseTicks = ticks;
		_onPoseTick = onTick;
		_usesWand = showWand;
	}

	private void UpdateItemPose()
	{
		_itemPoseTicks--;

		_sprite.Animation = "item-" + FacingDirection();
		_sprite.Frame = 0;
		_sprite.Pause();
		_sprite.FlipH = _facing.X < 0;

		if (_usesWand)
			_wand.ShowPose(_facing, _itemPoseTicks >= 8 ? 0 : 1);

		_onPoseTick?.Invoke(_itemPoseTicks);

		if (State == PlayerState.UsingItem && _itemPoseTicks <= 0)
			ChangeState(PlayerState.Normal);
	}

	public void BeginShovelPose(int ticks, System.Action<int> onTick = null)
	{
		ChangeState(PlayerState.Shoveling);
		_shovelTotal = _shovelTicks = ticks;
		_onShovelTick = onTick;
		Velocity = Vector2.Zero;
		EndSwordHold();
	}

	private void UpdateShovel()
	{
		_shovelTicks--;

		if (_shovelTicks > 0)
		{
			int frame = ((_shovelTotal - _shovelTicks) >> 4) & 1;
			_sprite.Animation = "shovel-" + FacingDirection();
			_sprite.Frame = frame;
			_sprite.Pause();
			_sprite.FlipH = _facing.X < 0;
		}

		_onShovelTick?.Invoke(_shovelTicks);

		if (State == PlayerState.Shoveling && _shovelTicks <= 0)
			ReturnToNormalNow();
	}

	public void BeginCarrying(CarriedObject carried, ItemButton button, AudioStream throwSound)
	{
		_carried = carried;
		_carryButton = button;
		_throwSound = throwSound;
		GetParent().AddChild(carried);
		ChangeState(PlayerState.Lifting);
	}

	private void UpdateLifting()
	{
		if (IsCarrying && !_carried.IsLifted)
		{
			ShowPose("grab", 1, "idle");
			return;
		}
		ReturnToNormalNow();
	}

	private bool TryThrow()
	{
		if (_carried != null && !IsInstanceValid(_carried))
			_carried = null;

		if (!IsCarrying || !ThrowPressed())
			return false;

		_carried.Throw(_facing);
		PlayOneShot(_throwSound);
		_carried = null;
		return true;
	}

	private bool ThrowPressed() => Input.IsActionJustPressed(ActionFor(_carryButton));
}
