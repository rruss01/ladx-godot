using Godot;

[Tool]
[GlobalClass]
public partial class ItemCatalog : Resource
{
	private const string CatalogPath = "res://engine/items/item_catalog.tres";

	[Export] public Godot.Collections.Array<ItemEntry> Entries { get; set; } = new();

	public static ItemCatalog Load() {
		Resource loaded = ResourceLoader.Load(CatalogPath);
		if (loaded is ItemCatalog catalog)
			return catalog;		
		string why = loaded == null
			? "file not found at that path"
			: $"loaded as {loaded.GetType().Name} (script: {loaded.GetScript().As<Script>()?.ResourcePath ?? "none"})";
		GD.PushWarning($"ItemCatalog: could not use {CatalogPath}: {why}");
		return null;
	}
	
	public ItemEntry Get(ItemId id)
	{
		foreach (ItemEntry entry in Entries)
			if (entry != null && entry.Id == id)
				return entry;
		return null;
	}
}
