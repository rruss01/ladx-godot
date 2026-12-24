using Godot;

[Tool]
public partial class Pickup : Area2D
{
	private ItemId _item;
	private Texture2D _override;
	private bool _collected;
	
	[Export] public ItemId Item 
	{ 
		get => _item; 
		set { _item = value; UpdateSprite(); } 
	}
	
	[Export] public Texture2D SpriteOverride
	{
		get => _override;
		set { _override = value; UpdateSprite(); }
	}
	
	[Export] public string OnceFlag { get; set; } = ""; 
	
	private static ItemEntry EntryFor(ItemId id) => ItemCatalog.Load()?.Get(id);
	
	private void OnBodyEntered(Node2D body)
	{
		if (_collected || body is not Player player || player.IsGettingItem) return;
		
		bool completesHeart = _item == ItemId.HeartPiece && Inventory.Instance.HeartPieces == 3;
		
		if (!ItemGrants.Give(Item)) return;
		
		_collected = true;
		GameState.Instance.Set(OnceFlag);
		if (_item == ItemId.HeartContainer)
			MusicManager.Instance?.BeginAfterBoss();
		if (_item >= ItemId.Instrument1 && _item <= ItemId.Instrument8)
			MusicManager.Instance?.EndAfterBoss();
		
		Sprite2D sprite = GetNode<Sprite2D>("Sprite");
		player.BeginGetItem(_item, sprite.Texture, sprite.Material, rise: false, ItemMessages.KeysFor(_item, completesHeart));
		QueueFree();
	}
	
	public override void _Ready() {
		UpdateSprite();
		if (Engine.IsEditorHint()) return;

		if (GameState.Instance.Has(OnceFlag))
		{
			QueueFree();
			return;
		}
		CollisionLayer = 0;
		CollisionMask = PhysicsLayers.Player;
		BodyEntered += OnBodyEntered;
	}
	
	private void UpdateSprite() {
		if (!IsNodeReady()) return;
		Sprite2D sprite = GetNodeOrNull<Sprite2D>("Sprite");
		if (sprite == null) return;
			
		sprite.Texture = _override ?? EntryFor(_item)?.WorldSprite;
		if (sprite.Texture == null && !Engine.IsEditorHint())
			GD.PushWarning($"Pickup: no world sprite for {_item}. Add it to item_catalog.tres.");
	}
}
