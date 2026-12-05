// Everything the player can be handed: by a chest, a floor pickup, a shop, an NPC.
//
// RULES (read before editing):
//  * NEVER renumber or reuse a value. A pickup in a .tscn stores the NUMBER, not the name,
//    so changing a value silently changes what every existing pickup gives.
//  * Add new items at the end of their group. Never insert in the middle.
//  * 0x00-0x22 are the original CHEST_* values, kept so chest tables from the disassembly
//    can be typed in as they are. Names follow this project (StoneSlab, BossKey).
public enum ItemId
{
	// ---- Original chest contents (constants/gameplay.asm, CHEST_*) ----
	PowerBracelet1  = 0x00,
	Shield1         = 0x01,
	Bow             = 0x02,
	Hookshot        = 0x03,
	MagicRod        = 0x04,
	PegasusBoots    = 0x05,
	Ocarina         = 0x06,
	RocsFeather     = 0x07,
	Shovel          = 0x08,
	MagicPowder     = 0x09,   // CHEST_MAGIC_POWDER_BAG
	Bombs           = 0x0A,   // CHEST_BOMB
	Sword1          = 0x0B,
	Flippers        = 0x0C,
	MagnifyingLens  = 0x0D,
	// 0x0E, 0x0F: unused in the original
	Medicine        = 0x10,
	TailKey         = 0x11,
	AnglerKey       = 0x12,
	FaceKey         = 0x13,
	BirdKey         = 0x14,
	GoldenLeaf      = 0x15,
	Map             = 0x16,   // dungeon items belong to the dungeon you are in
	Compass         = 0x17,
	StoneSlab       = 0x18,   // CHEST_STONE_BEAK
	BossKey         = 0x19,   // CHEST_NIGHTMARE_KEY
	SmallKey        = 0x1A,
	Rupees50        = 0x1B,
	Rupees20        = 0x1C,
	Rupees100       = 0x1D,
	Rupees200       = 0x1E,
	Rupees500       = 0x1F,
	Seashell        = 0x20,
	// 0x21 (a chest that only shows a message) and 0x22 (a chest that spawns a Zol) are
	// chest behaviours, not items. Handle them in the chest, not here.

	// ---- Project-specific: gear that has upgrade levels or isn't in the chest table ----
	Boomerang       = 0x40,
	Sword2          = 0x41,
	Shield2         = 0x42,   // Mirror Shield
	PowerBracelet2  = 0x43,
	Mushroom        = 0x44,   // magic powder's `Replaces` item

	// ---- Rewards ----
	// Floor drops (hearts, small rupees) are NOT here: they stay in Droppable.cs on purpose.
	HeartPiece      = 0x49,
	HeartContainer  = 0x4A,
	PieceOfPower    = 0x4B,
	GuardianAcorn   = 0x4C,
	SlimeKey        = 0x4D,
	TunicGold       = 0x51,   // the original's red tunic; Gold in your art
	TunicBlue       = 0x52,
	Photo           = 0x53,

	// ---- Instruments: consecutive on purpose (see section 5) ----
	Instrument1     = 0x58,   // Full Moon Cello
	Instrument2     = 0x59,   // Conch Horn
	Instrument3     = 0x5A,   // Sea Lily's Bell
	Instrument4     = 0x5B,   // Surf Harp
	Instrument5     = 0x5C,   // Wind Marimba
	Instrument6     = 0x5D,   // Coral Triangle
	Instrument7     = 0x5E,   // Organ of Evening Calm
	Instrument8     = 0x5F,   // Thunder Drum

	// ---- Trading sequence: 0x60 + the TradeItem value, also on purpose ----
	TradeBase       = 0x60,   // not an item: the zero point for the arithmetic in section 5
	TradeYoshiDoll  = 0x61,
	TradeRibbon     = 0x62,
	TradeDogFood    = 0x63,
	TradeBananas    = 0x64,
	TradeStick      = 0x65,
	TradeHoneycomb  = 0x66,
	TradePineapple  = 0x67,
	TradeHibiscus   = 0x68,
	TradeLetter     = 0x69,
	TradeBroom      = 0x6A,
	TradeFishingHook = 0x6B,
	TradeNecklace   = 0x6C,
	TradeScale      = 0x6D,
	TradeMagnifyingLens = 0x6E,

	// ---- Ocarina songs ----
	SongFrog        = 0x70,
	SongManbo       = 0x71,
	SongWindFish    = 0x72,
}
