using Godot;
using System.Collections.Generic;

public partial class Player
{
	// --- Got-item sequence ---
	public Vector2 HeldItemTop { get; set; } = new(0, -16);
	private const int GetItemRiseTicks = 16;
	private const int GetItemJingleTick = 8;
	private const int GetItemTextTick = 38;
	private int _getItemTick;
	private bool _getItemRises;
	private ItemId _getItemId;
	private Sprite2D _heldIcon;
	private readonly Queue<string> _getItemKeys = new();
	private bool _getItemBoxOpen;
	private AudioStreamPlayer _jingle;
	private bool JingleStillPlaying() => (IsInstanceValid(_jingle) && _jingle.Playing) || (MusicManager.Instance?.JingleActive ?? false);
	private AudioStream _getItemSound;
	private bool _getItemFanfare;

	private bool TryOpenChest()
	{
		if (InAir || _facing != Vector2I.Up) return false;
		if (!Input.IsActionJustPressed("button_a") && !Input.IsActionJustPressed("button_b")) return false;

		Vector2 probe = FrontProbe;

		// Ask first, change later
		if (InteractiveTiles.Instance?.CanInteract(probe, Interaction.Open) != true) return false;

		ItemId? contents = ChestContents.For(
			MapManager.Instance.CurrentMapId,
			MapManager.Instance.Scroller.CurrentRoom);
		if (contents is not ItemId item) return false; // no entry: leave the chest closed
		if (!ItemGrants.Give(item)) return false;

		InteractiveTiles.Instance.TryInteract(probe, Interaction.Open);

		Texture2D icon = ItemCatalog.Load()?.Get(item)?.WorldSprite;
		PlayOneShot(ChestSound);
		BeginGetItem(item, icon, ItemIconMaterial, rise: true, ItemMessages.KeysFor(item, false));
		return true;
	}

	public void BeginGetItem(ItemId item, Texture2D icon, Material material, bool rise, params string[] messageKeys)
	{
		ChangeState(PlayerState.GettingItem);
		_getItemId = item;
		_getItemTick = 1;
		_getItemRises = rise;
		ItemEntry entry = ItemCatalog.Load()?.Get(item);
		_getItemSound = entry?.GetSound ?? GotItemSound;
		_getItemFanfare = entry?.GetSoundIsFanfare ?? false;
		_getItemKeys.Clear();
		foreach (string key in messageKeys)
			if (!string.IsNullOrEmpty(key))
				_getItemKeys.Enqueue(key);
		_getItemBoxOpen = false;

		_heldIcon = new Sprite2D { Texture = icon, Material = material, ZIndex = 1 };
		AddChild(_heldIcon);
		if (!rise)
			_heldIcon.Position = HeldItemTop + new Vector2(0, Sink);
	}

	private void UpdateGetItem()
	{
		_getItemTick++;

		// The original's got-item pose always faces the camera. Use your own animation if you
		// have one named "getitem"; otherwise fall back to the item pose.
		ShowFrame(PoseOr("get-item", "item-down"), 0);

		// Rise for 16 ticks, then hold.
		float t = _getItemRises ? Mathf.Min(_getItemTick, GetItemRiseTicks) / (float)GetItemRiseTicks : 1f;
		_heldIcon.Position = HeldItemTop * t + new Vector2(0, Sink);

		if (_getItemTick == GetItemJingleTick)
		{
			if (_getItemFanfare) MusicManager.Instance.PlayJingle(_getItemSound);
			else _jingle = Sfx.Play(_getItemSound);
		}

		if (_getItemTick >= GetItemTextTick && !_getItemBoxOpen && !JingleStillPlaying())
		{
			if (_getItemKeys.Count == 0)
			{
				bool instrument = _getItemId >= ItemId.Instrument1 && _getItemId <= ItemId.Instrument8;
				ChangeState(_getItemId == ItemId.Sword1 ? PlayerState.SwordCeremony : 
					instrument ? PlayerState.PlayingInstrument : PlayerState.Normal);
					MapManager.Instance?.LeaveDungeon();
				return;
			}
			if (TextBox.Instance.OpenKey(_getItemKeys.Peek()))
			{
				_getItemKeys.Dequeue();
				_getItemBoxOpen = true;
				// The box pauses the game, so this signal is how we hear it close.
				TextBox.Instance.Connect(TextBox.SignalName.Finished,
					Callable.From(OnGetItemTextFinished), (uint)GodotObject.ConnectFlags.OneShot);
			}
			// Open() can return false (cooldown, or the game is paused): it'll retry next tick.
		}
	}

	private void OnGetItemTextFinished() => _getItemBoxOpen = false;

	private void DropHeldIcon()
	{
		_heldIcon?.QueueFree();
		_heldIcon = null;
	}
}
