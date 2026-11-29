using Godot;

[GlobalClass]
public partial class ItemRocsFeather : ItemData
{
	[Export] public AudioStream JumpSound { get; set; }
	private readonly int JumpVelocity = 32;
	
	public override void OnPress(Player player, ItemButton button) {
		player.StartAir(JumpVelocity);
		player.PlayOneShot(JumpSound);
	}
}
