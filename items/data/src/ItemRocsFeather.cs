using Godot;

[GlobalClass]
public partial class ItemRocsFeather : ItemData
{
	private readonly int JumpVelocity = 32;
	
	public override void OnPress(Player player, ItemButton button) {
		player.StartAir(JumpVelocity, jumpSound: true);
	}
}
