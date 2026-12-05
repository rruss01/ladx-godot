using Godot;
using System;

public static class ItemGrants
{
	private static readonly System.Collections.Generic.Dictionary<ItemId, string> Equippables = new() 
	{
		[ItemId.PowerBracelet1] = "res://items/data/bracelet1.tres",
		[ItemId.PowerBracelet2] = "res://items/data/bracelet2.tres",
		[ItemId.Shield1]        = "res://items/data/shield1.tres",
		[ItemId.Shield2]        = "res://items/data/shield2.tres",
		[ItemId.Sword1]         = "res://items/data/sword1.tres",
		[ItemId.Sword2]         = "res://items/data/sword2.tres",
		[ItemId.Bow]            = "res://items/data/bow.tres",
		[ItemId.Bombs]          = "res://items/data/bombs.tres",
		[ItemId.Boomerang]      = "res://items/data/boomerang.tres",
		[ItemId.Hookshot]       = "res://items/data/hookshot.tres",
		[ItemId.MagicRod]       = "res://items/data/magic_wand.tres",
		[ItemId.MagicPowder]    = "res://items/data/magic_powder.tres",
		[ItemId.Mushroom]       = "res://items/data/mushroom.tres",
		[ItemId.PegasusBoots]   = "res://items/data/pegasus_boots.tres",
		[ItemId.Ocarina]        = "res://items/data/ocarina.tres",
		[ItemId.RocsFeather]    = "res://items/data/rocs_feather.tres",
		[ItemId.Shovel]         = "res://items/data/shovel.tres"
	};
	
	private static bool IsDungeonItem(ItemId id) =>
		id is ItemId.Map or ItemId.Compass or ItemId.StoneSlab or ItemId.BossKey or ItemId.SmallKey;

	public static bool Give(ItemId id)
	{
		Inventory inv = Inventory.Instance;
	
		if (Equippables.TryGetValue(id, out string path))
			return inv.Add(GD.Load<ItemData>(path));

		if (IsDungeonItem(id) && inv.CurrentDungeon < 0)
		{
			GD.PushWarning($"ItemGrants: {id} needs CurrentDungeon to be set.");
			return false;
		}

		switch (id)
		{
			case ItemId.Flippers:   inv.GiveFlippers(); return true;
			case ItemId.Medicine:   inv.GiveMedicine(); return true;
			case ItemId.Seashell:   inv.AddSeashell(); return true;
			case ItemId.GoldenLeaf: inv.AddGoldenLeaf(); return true;
			case ItemId.HeartPiece: inv.AddHeartPiece(); return true;
			case ItemId.HeartContainer: inv.AddHeartContainer(); return true;
	
			case ItemId.TailKey:    inv.GiveKey(KeyItems.TailKey); return true;
			case ItemId.AnglerKey:  inv.GiveKey(KeyItems.AnglerKey); return true;
			case ItemId.FaceKey:    inv.GiveKey(KeyItems.FaceKey); return true;
			case ItemId.BirdKey:    inv.GiveKey(KeyItems.BirdKey); return true;
			case ItemId.SlimeKey:   inv.GiveKey(KeyItems.SlimeKey); return true;
	
			// Dungeon items go to the dungeon in which the player is standing
			case ItemId.Map:       inv.GiveDungeonItem(inv.CurrentDungeon, DungeonItem.Map); return true;
			case ItemId.Compass:   inv.GiveDungeonItem(inv.CurrentDungeon, DungeonItem.Compass); return true;
			case ItemId.StoneSlab: inv.GiveDungeonItem(inv.CurrentDungeon, DungeonItem.StoneSlab); return true;
			case ItemId.BossKey:   inv.GiveDungeonItem(inv.CurrentDungeon, DungeonItem.BossKey); return true;
			case ItemId.SmallKey:  inv.AddSmallKey(inv.CurrentDungeon); return true;
	
			case ItemId.Rupees20:  inv.AddRupees(20); return true;
			case ItemId.Rupees50:  inv.AddRupees(50); return true;
			case ItemId.Rupees100: inv.AddRupees(100); return true;
			case ItemId.Rupees200: inv.AddRupees(200); return true;
			case ItemId.Rupees500: inv.AddRupees(500); return true;
	
			case ItemId.PieceOfPower:  inv.StartPowerUp(PowerUp.PieceOfPower); return true;
			case ItemId.GuardianAcorn: inv.StartPowerUp(PowerUp.GuardianAcorn); return true;
	
			case ItemId.TunicGold: inv.SetTunic(Inventory.TunicType.Gold); return true;
			case ItemId.TunicBlue: inv.SetTunic(Inventory.TunicType.Blue); return true;
			case ItemId.Photo:     inv.AddPhoto(); return true;
	
			case ItemId.SongFrog:    inv.LearnSong(Songs.FrogsSongOfTheSoul); return true;
			case ItemId.SongManbo:   inv.LearnSong(Songs.ManbosMambo); return true;
			case ItemId.SongWindFish: inv.LearnSong(Songs.BalladOfTheWindFish); return true;
		}
	
		// The two arithmetic groups (section 5).
		if (id >= ItemId.Instrument1 && id <= ItemId.Instrument8)
		{
			inv.GiveInstrument(id - ItemId.Instrument1 + 1);
			return true;
		}
		if (id >= ItemId.TradeYoshiDoll && id <= ItemId.TradeMagnifyingLens)
		{
			inv.SetTrade((TradeItem)(id - ItemId.TradeBase));
			return true;
		}
	
		GD.PushWarning($"ItemGrants: no rule for {id}.");
		return false;
	}
}
