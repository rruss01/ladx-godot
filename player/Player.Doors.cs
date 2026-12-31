using Godot;
using System;

public partial class Player
{
	private Vector2I _unlockCell;
	private int _unlockTicks;
	private void ResetUnlockPush() => _unlockTicks = 0;
	
	private void TryUnlockDoor()
	{
		InteractiveTiles iTiles = InteractiveTiles.Instance;
		Inventory inventory = Inventory.Instance;
		if (iTiles == null || inventory == null || inventory.CurrentDungeon < 0) return;

		Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);

		if (!iTiles.CanInteract(probe, Interaction.Unlock) && !iTiles.CanInteract(probe, Interaction.BossUnlock))
			return;
		if (iTiles.CanInteract(probe, Interaction.BossUnlock))
		{
			if (!inventory.HasDungeonItem(inventory.CurrentDungeon, DungeonItem.BossKey))
				return;
			iTiles.TryInteract(probe, Interaction.BossUnlock);
			PlayOneShot(iTiles.UnlockSound);
			return;
		}

		Vector2I cell = new(Mathf.FloorToInt(probe.X / 16), Mathf.FloorToInt(probe.Y / 16));
		if (cell != _unlockCell)
		{
			_unlockCell = cell;
			_unlockTicks = 0;
		}
		if (++_unlockTicks < iTiles.TicksFor(probe, Interaction.Unlock))
			return;
		_unlockTicks = 0;

		if (!inventory.TrySpendSmallKey(inventory.CurrentDungeon))
			return;
			
		iTiles.TryInteract(probe, Interaction.Unlock);
		PlayOneShot(iTiles.UnlockSound);
	}
}
