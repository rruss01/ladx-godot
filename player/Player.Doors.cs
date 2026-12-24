using Godot;
using System;

public partial class Player
{
	private void TryUnlockDoor()
	{
		InteractiveTiles iTiles = InteractiveTiles.Instance;
		Inventory inventory = Inventory.Instance;
		if (iTiles == null || inventory == null || inventory.CurrentDungeon < 0) return;

		Vector2 probe = SwordHitbox.TileProbePoint(_facing, GlobalPosition + SpriteTopLeftOffset);

		if (!iTiles.CanInteract(probe, Interaction.Unlock))
			return;
		if (iTiles.CanInteract(probe, Interaction.BossUnlock))
		{
			if (!inventory.HasDungeonItem(inventory.CurrentDungeon, DungeonItem.BossKey))
				return;
			iTiles.TryInteract(probe, Interaction.BossUnlock);
			PlayOneShot(iTiles.UnlockSound);
			return;
		}
		if (!inventory.TrySpendSmallKey(inventory.CurrentDungeon))
			return;
			
		iTiles.TryInteract(probe, Interaction.Unlock);
		PlayOneShot(iTiles.UnlockSound);
	}
}
