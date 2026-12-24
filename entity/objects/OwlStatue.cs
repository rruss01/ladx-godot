using Godot;

public partial class OwlStatue : StaticBody2D, IReadable
{
    private const string NoBeakKey = "DLG_110";

    public void Read(Player player)
    {
        Inventory inventory = Inventory.Instance;
        bool hasBeak = inventory != null && inventory.CurrentDungeon >= 0
            && inventory.HasDungeonItem(inventory.CurrentDungeon, DungeonItem.StoneSlab);

        Vector2I room = MapManager.Instance?.Scroller.CurrentRoom ?? Vector2I.Zero;
        string hint = RoomEvents.Instance?.HintFor(room) ?? "";
        TextBox.Instance?.OpenKey(hasBeak && hint != "" ? hint : NoBeakKey);
    }
}