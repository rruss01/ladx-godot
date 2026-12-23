using Godot;

[GlobalClass]
public partial class ItemRocsFeather : ItemData
{
	private readonly int JumpVelocity = 32;
	
	public override void OnPress(Player player, ItemButton button) {
		
		if (player.IsSideView)
			player.StartSideJump(button);
		else
			player.StartAir(JumpVelocity, jumpSound: true);
	}


}
