using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

// Grabs chest contents using positional data
public static class ChestContents
{
	private const string Path = "res://maps/data/chests.json";
	private static Dictionary<string, ItemId> _table;

	// Returns null when this chest has no entry, so the caller can refuse to open it.
	public static ItemId? For(string mapId, Vector2I room, int index = 0)
	{
		_table ??= Load();
		string key = $"{mapId}:{room.X:X}{room.Y:X}:{index}";
		if (_table.TryGetValue(key, out ItemId item)) return item;

		GD.PushWarning($"ChestContents: no entry for '{key}' in {Path}.");
		return null;
	}

	private static Dictionary<string, ItemId> Load()
	{
		var table = new Dictionary<string, ItemId>();
		string text = Godot.FileAccess.GetFileAsString(Path);
		if (string.IsNullOrEmpty(text))
		{
			GD.PushError($"ChestContents: could not read {Path}");
			return table;
		}

		using JsonDocument doc = JsonDocument.Parse(text);
		foreach (JsonProperty entry in doc.RootElement.EnumerateObject())
		{
			if (Enum.TryParse(entry.Value.GetString(), out ItemId id))
				table[entry.Name] = id;
			else
				GD.PushWarning($"ChestContents: '{entry.Value.GetString()}' (for {entry.Name}) is not an ItemId.");
		}
		return table;
	}
	
	// Anything NOT listed gets the short treasure jingle.
	private static readonly HashSet<ItemId> LongFanfare = new()
	{
		ItemId.PowerBracelet1, ItemId.Shield1, ItemId.Bow, ItemId.Hookshot, ItemId.MagicRod,
		ItemId.PegasusBoots, ItemId.Ocarina, ItemId.RocsFeather, ItemId.Shovel, ItemId.Sword1,
		ItemId.Flippers, ItemId.MagnifyingLens, ItemId.TailKey, ItemId.AnglerKey,
		ItemId.FaceKey, ItemId.BirdKey, ItemId.GoldenLeaf,
		ItemId.HeartPiece, ItemId.SlimeKey, ItemId.Mushroom,   // floor pickups (toadstool = Mushroom)
	};
	
	public static bool UsesLongFanfare(ItemId item) => LongFanfare.Contains(item);
}
