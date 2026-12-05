using Godot;
using System;

public enum TradeItem {
	None, YoshiDoll, Ribbon, DogFood, Bananas, Stick, Honeycomb, Pineapple,
	Hibiscus, Letter, Broom, FishingHook, Necklace, Scale, MagnifyingLens
}

[Flags]
public enum Songs {
	None = 0,
	FrogsSongOfTheSoul = 1,
	ManbosMambo = 2,
	BalladOfTheWindFish = 4,
}

[Flags]
public enum KeyItems {
	None = 0,
	TailKey = 1, AnglerKey = 2, FaceKey = 4, BirdKey = 8, SlimeKey = 16,
}

public enum PowerUp { None, PieceOfPower, GuardianAcorn }
public enum DungeonItem { Map, Compass, StoneSlab, BossKey }

public struct DungeonItems {
	public bool Map, Compass, StoneSlab, BossKey;
	public int SmallKeys;
}

public enum ItemButton { B = 0, A = 1 }
public enum AmmoType { Bombs, Arrows, Powder }


public partial class Inventory : Node
{
	public const int ItemSlots = 10;
	public static Inventory Instance { get; private set; }
	
	private static readonly int[][] AmmoMax = {
		[30, 60], // Bombs
		[30, 60], // Arrows
		[20, 40]  // Magic Powder
	};

	[Signal] public delegate void SlotChangedEventHandler(int slot, ItemData item);
	[Signal] public delegate void EquippedChangedEventHandler(int button, ItemData item);
	[Signal] public delegate void AmmoChangedEventHandler();
	[Signal] public delegate void HealthChangedEventHandler(int health, int maxHealth);
	[Signal] public delegate void RupeesChangedEventHandler(int amount);
	[Signal] public delegate void RupeesSteppedEventHandler();
	[Signal] public delegate void CollectiblesChangedEventHandler();
	[Signal] public delegate void PlayerDiedEventHandler();

	// --- Passive items (nothing to equip) ---
	public bool HasFlippers  { get; private set; } // wHasFlippers
	public bool HasMedicine  { get; private set; } // wHasMedicine

	// --- Trading sequence, and what you swapped for the boomerang ---
	public TradeItem Trade { get; private set; } = TradeItem.None;
	// The original stores the item you traded away so you get it back when you trade back.
	// Add this when you build the boomerang trade (it's null/None until then).
	public TradeItem BoomerangTradedFor { get; private set; } = TradeItem.None;

	// --- Counters ---
	public int Seashells { get; private set; }	// wSeashellsCount
	public int GoldenLeaves { get; private set; }	// wGoldenLeavesCount (0-5)
	public int HeartPieces  { get; private set; }	// wHeartPiecesCount (0-3; the 4th makes a container)

	// --- Keys, instruments, songs, power-up ---
	public KeyItems Keys { get; private set; }	   // 4 dungeon-entrance keys + Slime Key
	public Songs KnownSongs { get; private set; }	// wOcarinaSongFlags
	public Songs SelectedSong { get; private set; }  // wSelectedSongIndex (one bit set, or None)
	public PowerUp ActivePowerUp { get; private set; } // wActivePowerUp
	public int PowerUpHits { get; private set; }	 // counts down; see section 5
	private const int PowerUpMaxHits = 3;

	private readonly bool[] _instruments = new bool[DungeonCount];   // wHasInstrument1..8
	private readonly DungeonItems[] _dungeons = new DungeonItems[DungeonCount];
	public const int DungeonCount = 9;

	public int CurrentDungeon { get; set; } = -1;
	private static bool ValidDungeon(int dungeon) => dungeon >= 0 && dungeon < DungeonCount;

	// --- Sub-Menu in Inventory when pressing Select ---
	public enum TunicType { Red, Gold, Blue }
	public TunicType Tunic { get; private set; } = TunicType.Red;
	public int Photos { get; private set; }
	public void SetTunic(TunicType t) { Tunic = t; Changed(); }
	public void AddPhoto() { Photos = Mathf.Min(Photos + 1, 12); Changed(); }

	// DEBUG
	[Export] public ItemData StartingB { get; set; }
	[Export] public ItemData StartingA { get; set; }
	[Export] public Godot.Collections.Array<ItemData> StartingItems { get; set; } = new();
		
	private readonly ItemData[] _slots = new ItemData[ItemSlots];
	private readonly ItemData[] _equipped = new ItemData[2];
	public Godot.Collections.Array<ItemData> CurrentItems;

	private readonly int[] _ammoCount = new int[AmmoMax.Length];
	private readonly int[] _ammoLevel = new int[AmmoMax.Length];

	public int GetAmmo(AmmoType type) => _ammoCount[(int)type];
	public int GetMaxAmmo(AmmoType type) => AmmoMax[(int)type][_ammoLevel[(int)type]];
	
	public int RupeeCount = 0;
	private const int MaxRupees = 999;
	private int _addBuffer;
	private int _subBuffer;
	
	public int CurrentHealth = 6;
	public int MaxHealth = 6;
	public const int MaxHeartContainers = 14;
	
	public void AddRupees(int amount) => _addBuffer += amount;
	public void SpendRupees(int amount) => _subBuffer += amount;
	public bool HasRupees(int amount) => RupeeCount - _subBuffer >= amount;

	private static int StepFor(int buffer) => Mathf.Min(buffer / 32 + 1, 9);

	public override void _PhysicsProcess(double delta)
	{
		if ((Engine.GetPhysicsFrames() & 1) != 0) return;

		bool stepped = false;

		if (_addBuffer > 0)
		{
			int step = StepFor(_addBuffer);
			_addBuffer -= step;
			RupeeCount += step;
			if (RupeeCount > MaxRupees)
			{
				RupeeCount = MaxRupees;
				_addBuffer = 0;
			}
			stepped = true;
		}

		if (_subBuffer > 0)
		{
			int step = StepFor(_subBuffer);
			_subBuffer -= step;
			RupeeCount -= step;
			if (RupeeCount < 0)
			{
				RupeeCount = 0;
				_subBuffer = 0;
			}
			stepped = true;
		}
		if (stepped)
		{
			EmitSignal(SignalName.RupeesChanged, RupeeCount);
			EmitSignal(SignalName.RupeesStepped);
		}
	}

	public void AddAmmo(AmmoType type, int amount) {
		_ammoCount[(int)type] = Mathf.Min(GetAmmo(type) + amount, GetMaxAmmo(type));
		EmitSignal(SignalName.AmmoChanged);
	}
	public void AddHealth(int halfHearts) { 
		CurrentHealth = Mathf.Min(CurrentHealth + halfHearts, MaxHealth); 
		EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
	}
	
	public void AddHeartContainer() {
		if (MaxHealth < MaxHeartContainers * 2)
			MaxHealth += 2; // units are in half hearts
		
		while (CurrentHealth < MaxHealth) {
			CurrentHealth++;
			EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
		}
	}

	private void SetHealth(int value)
	{
		CurrentHealth = Mathf.Clamp(value, 0, MaxHealth);
		EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
	}

	// Damage is in half hearts. Returns the damage actually taken.
	public int TakeDamage(int halfHearts) {
		int damage = Math.Max(0, halfHearts);

		if (Tunic == TunicType.Blue)
			damage = (damage + 1) / 2;
		else if (ActivePowerUp == PowerUp.GuardianAcorn)
			damage = damage == 1 ? 0 : (damage + 1) / 2;

		// Count the hit AFTER applying the modifiers, so the third hit still benefits.
		if (ActivePowerUp != PowerUp.None && ++PowerUpHits >= PowerUpMaxHits)
			ClearPowerUp();

		if (damage > 0) {
			SetHealth(CurrentHealth - damage);
			if (CurrentHealth <= 0)
				EmitSignal(SignalName.PlayerDied);
		}
		return damage;
	}

	// rewrite to TrySpendAmmo?
	public bool TrySpendAmmo(AmmoType type, int amount) {
		if (GetAmmo(type) < amount) return false;
		_ammoCount[(int)type] -= amount;
		EmitSignal(SignalName.AmmoChanged);
		return true;
	}

	public void UpgradeAmmo(AmmoType type)
	{
		int level = _ammoLevel[(int)type];
		if (level + 1 >= AmmoMax[(int)type].Length) return;
		_ammoLevel[(int)type] = level + 1;
		_ammoCount[(int)type] = GetMaxAmmo(type);
		EmitSignal(SignalName.AmmoChanged);
	}

	public void StartPowerUp(PowerUp kind)
	{
		ActivePowerUp = kind;
		PowerUpHits = 0;
		Changed();
	}

	public void ClearPowerUp()
	{
		ActivePowerUp = PowerUp.None;
		PowerUpHits = 0;
		Changed();
	}
	
	public override void _EnterTree() {
		Instance = this;
	}
	
	public override void _Ready()
	{
		SetHealth(MaxHealth);
		AddAmmo(AmmoType.Bombs, 20);
		AddAmmo(AmmoType.Arrows, 20);
		AddAmmo(AmmoType.Powder, 20);
		CurrentItems = StartingItems;
		_equipped[(int)ItemButton.B] = StartingB;
		_equipped[(int)ItemButton.A] = StartingA;
		for (int i = 0; i < CurrentItems.Count && i < ItemSlots; i++)
			_slots[i] = CurrentItems[i];
	}
	
	public ItemData GetSlot(int slot) => _slots[slot];
	public ItemData GetEquipped(ItemButton button) => _equipped[(int)button];
	
	// Attempt to add item to inventory
	public bool Add(ItemData item)
	{
		if (item == null || Has(item))
			return false;

		// Item upgrade?
		if (item.Replaces != null) {
			// The original's order: B, A, then the grid.
			for (int b = 0; b < _equipped.Length; b++) {
				if (_equipped[b] == null) {
					_equipped[b] = item;
					EmitSignal(SignalName.EquippedChanged, b, item);
					return true;
				}
			}
			for (int i = 0; i < ItemSlots; i++) {
				if (_slots[i] == item.Replaces)
				{
					_slots[i] = item;
					EmitSignal(SignalName.SlotChanged, i, item);
					return true;
				}
			}
		}
		// Equip to B or A if empty
		for (int b = 0; b < _equipped.Length; b++) {
			if (_equipped[b] == null) {
				_equipped[b] = item;
				EmitSignal(SignalName.EquippedChanged, b, item);
				return true;
			}
		}

		// Get next empty slot
		for (int i = 0; i < ItemSlots; i++) {
			if (_slots[i] == null) {
				_slots[i] = item;
				EmitSignal(SignalName.SlotChanged, i, item);
				return true;
			}
		}
		return false; // No room. Should never run.
	}

	public bool Has(ItemData item)
	{
		if (_equipped[0] == item || _equipped[1] == item)
			return true;
		foreach (ItemData slotItem in _slots)
			if (slotItem == item)
				return true;
		return false;
	}

	public void Equip(int slot, ItemButton button)
	{
		ItemData chosen = _slots[slot];

		ItemData previous = _equipped[(int)button];
		_slots[slot] = previous;
		_equipped[(int)button] = chosen;

		EmitSignal(SignalName.SlotChanged, slot, previous);
		EmitSignal(SignalName.EquippedChanged, (int)button, chosen);
	}
	
	public void Remove(ItemData item) {
	for (int b = 0; b < _equipped.Length; b++)
		if (_equipped[b] == item)
		{
			_equipped[b] = null;
			EmitSignal(SignalName.EquippedChanged, b, (ItemData)null);
		}

	for (int i = 0; i < ItemSlots; i++)
		if (_slots[i] == item)
		{
			_slots[i] = null;
			EmitSignal(SignalName.SlotChanged, i, (ItemData)null);
		}
	}

	private void Changed() => EmitSignal(SignalName.CollectiblesChanged);

	// --- Passive items ---
	public void GiveFlippers()  { HasFlippers = true;  Changed(); }
	public void GiveMedicine()  { HasMedicine = true;  Changed(); }
	public void UseMedicine()   { HasMedicine = false; Changed(); }   // you only hold one
	
	// --- Trading ---
	public void SetTrade(TradeItem item) { Trade = item; Changed(); }
	public bool HasTrade(TradeItem item) => Trade == item;
	
	// --- Counters ---
	public void AddSeashell()	{ Seashells++; Changed(); }
	public void AddGoldenLeaf()  { GoldenLeaves = Mathf.Min(GoldenLeaves + 1, 5); Changed(); }
	
	public void AddHeartPiece()
	{
		// Four pieces = one container. Your existing AddHeartContainer does the heal.
		if (++HeartPieces >= 4) { HeartPieces = 0; AddHeartContainer(); }
		Changed();
	}
	
	// --- Keys ---
	public bool HasKey(KeyItems key) => (Keys & key) != 0;
	public void GiveKey(KeyItems key) { Keys |= key; Changed(); }
	
	// --- Instruments (0-7) ---
	public bool HasInstrument(int dungeon) => ValidDungeon(dungeon) && _instruments[dungeon];
	public void GiveInstrument(int dungeon) { 
		if (!ValidDungeon(dungeon)) return;
		_instruments[dungeon] = true; 
		Changed(); 
	}
	
	// --- Ocarina ---
	public bool HasSong(Songs song) => (KnownSongs & song) != 0;
	public void LearnSong(Songs song)
	{
		KnownSongs |= song;
		if (SelectedSong == Songs.None) SelectedSong = song;   // first song is selected automatically
		Changed();
	}
	
	// Cycles to the next song you KNOW (the menu calls this). Skips songs you don't have.
	public void CycleSong()
	{
		Songs[] order = { Songs.FrogsSongOfTheSoul, Songs.ManbosMambo, Songs.BalladOfTheWindFish };
		int start = Array.IndexOf(order, SelectedSong);
		for (int step = 1; step <= order.Length; step++)
		{
			Songs candidate = order[(start + step + order.Length) % order.Length];
			if (HasSong(candidate)) { SelectedSong = candidate; break; }
		}
		Changed();
	}
	
	// --- Dungeon items ---
	public DungeonItems GetDungeon(int dungeon) => ValidDungeon(dungeon) ? _dungeons[dungeon] : default;
	public bool HasDungeonItem(int dungeon, DungeonItem item) => item switch
	{
		DungeonItem.Map	   => _dungeons[dungeon].Map,
		DungeonItem.Compass   => _dungeons[dungeon].Compass,
		DungeonItem.StoneSlab => _dungeons[dungeon].StoneSlab,
		DungeonItem.BossKey   => _dungeons[dungeon].BossKey,
		_ => false,
	};
	
	public void GiveDungeonItem(int dungeon, DungeonItem item)
	{
		DungeonItems d = _dungeons[dungeon];
		switch (item)
		{
			case DungeonItem.Map: d.Map = true; break;
			case DungeonItem.Compass: d.Compass = true; break;
			case DungeonItem.StoneSlab: d.StoneSlab = true; break;
			case DungeonItem.BossKey: d.BossKey = true; break;
		}
		_dungeons[dungeon] = d;
		Changed();
	}
	
	public void AddSmallKey(int dungeon)
	{
		DungeonItems d = _dungeons[dungeon];
		d.SmallKeys++;
		_dungeons[dungeon] = d;
		Changed();
	}
	
	// Doors call this. Returns false (and spends nothing) when you have no key.
	public bool TrySpendSmallKey(int dungeon)
	{
		DungeonItems d = _dungeons[dungeon];
		if (d.SmallKeys <= 0) return false;
		d.SmallKeys--;
		_dungeons[dungeon] = d;
		Changed();
		return true;
	}
}
