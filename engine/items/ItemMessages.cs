using System.Collections.Generic;

// Which row of dialogue.csv each item shows when you pick it up.
//
// The keys are the original game's dialog numbers ("DLG_04F" is Dialog04F in the
// disassembly), so any line can be traced back to the source. The text itself lives
// only in the CSV; this class just says which key goes with which item.
//
// Items with no entry (Bow, HeartContainer, Photo, Rupees500) had no got-item message
// in the original, so KeyFor returns null and the pickup simply shows no text.
public static class ItemMessages
{
	private static readonly Dictionary<ItemId, string> Keys = new()
	{
		[ItemId.PowerBracelet1] = "DLG_090",
		[ItemId.Shield1] = "DLG_091",
		[ItemId.Hookshot] = "DLG_093",
		[ItemId.MagicRod] = "DLG_094",
		[ItemId.PegasusBoots] = "DLG_095",
		[ItemId.Ocarina] = "DLG_096",
		[ItemId.RocsFeather] = "DLG_097",
		[ItemId.Shovel] = "DLG_098",
		[ItemId.MagicPowder] = "DLG_099",
		[ItemId.Bombs] = "DLG_09A",
		[ItemId.Sword1] = "DLG_09B",
		[ItemId.Flippers] = "DLG_09C",
		[ItemId.MagnifyingLens] = "DLG_09D",
		[ItemId.Medicine] = "DLG_0A0",
		[ItemId.TailKey] = "DLG_0A1",
		[ItemId.AnglerKey] = "DLG_0A3",
		[ItemId.FaceKey] = "DLG_0A4",
		[ItemId.BirdKey] = "DLG_0A5",
		[ItemId.GoldenLeaf] = "DLG_0E8",
		[ItemId.Map] = "DLG_0A6",
		[ItemId.Compass] = "DLG_0A7",
		[ItemId.StoneSlab] = "DLG_0A8",
		[ItemId.BossKey] = "DLG_0A9",
		[ItemId.SmallKey] = "DLG_0AA",
		[ItemId.Rupees20] = "DLG_0AB",
		[ItemId.Rupees50] = "DLG_0AC",
		[ItemId.Rupees100] = "DLG_0AD",
		[ItemId.Rupees200] = "DLG_0AE",
		[ItemId.Seashell] = "DLG_0EF",
		[ItemId.Boomerang] = "DLG_224",
		[ItemId.Sword2] = "DLG_09F",
		[ItemId.Shield2] = "DLG_0ED",
		[ItemId.PowerBracelet2] = "DLG_0EE",
		[ItemId.Mushroom] = "DLG_00F",
		[ItemId.HeartPiece] = "DLG_04F",
		[ItemId.PieceOfPower] = "DLG_008",
		[ItemId.GuardianAcorn] = "DLG_0EC",
		[ItemId.SlimeKey] = "DLG_0A2",
		[ItemId.TunicGold] = "DLG_25B",
		[ItemId.TunicBlue] = "DLG_25A",
		[ItemId.Instrument1] = "DLG_100",
		[ItemId.Instrument2] = "DLG_101",
		[ItemId.Instrument3] = "DLG_102",
		[ItemId.Instrument4] = "DLG_103",
		[ItemId.Instrument5] = "DLG_104",
		[ItemId.Instrument6] = "DLG_105",
		[ItemId.Instrument7] = "DLG_106",
		[ItemId.Instrument8] = "DLG_107",
		[ItemId.TradeYoshiDoll] = "DLG_044",
		[ItemId.TradeRibbon] = "DLG_129",
		[ItemId.TradeDogFood] = "DLG_182",
		[ItemId.TradeBananas] = "DLG_1CB",
		[ItemId.TradeStick] = "DLG_164",
		[ItemId.TradeHoneycomb] = "DLG_1C1",
		[ItemId.TradePineapple] = "DLG_1D0",
		[ItemId.TradeHibiscus] = "DLG_174",
		[ItemId.TradeLetter] = "DLG_16A",
		[ItemId.TradeBroom] = "DLG_136",
		[ItemId.TradeFishingHook] = "DLG_15E",
		[ItemId.TradeNecklace] = "DLG_1EC",
		[ItemId.TradeScale] = "DLG_1F5",
		[ItemId.TradeMagnifyingLens] = "DLG_09D",
		[ItemId.SongWindFish] = "DLG_013",
		[ItemId.SongFrog] = "DLG_0DF",
		[ItemId.SongManbo] = "DLG_188",
	};

	public static string KeyFor(ItemId id) => Keys.TryGetValue(id, out string key) ? key : null;

	public static string[] KeysFor(ItemId id, bool completesHeartContainer = false)
	{
		string key = KeyFor(id);
		if (key == null)
			return System.Array.Empty<string>();

		if (id == ItemId.HeartPiece && completesHeartContainer)
			return [key, FourthHeartPiece];

		return [key];
	}

	// Follow-ups that depend on game state, not on the item alone.
	public const string FourthHeartPiece = "DLG_050";  // "You collected four Pieces of Heart..."
	public const string FinalGoldenLeaf = "DLG_0E9";   // the fifth leaf plays this instead of DLG_0E8
}
