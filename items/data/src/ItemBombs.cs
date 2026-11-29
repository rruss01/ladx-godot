using Godot;
using System;

[GlobalClass]
public partial class ItemBombs : ItemData
{
	[Export] public PackedScene BombScene { get; set; }
	[Export] public int LiftStageTicks { get; set; } = 4;   // bracelet 2 timing: 4 ticks per stage
	[Export] public AudioStream LiftSound { get; set; }     // assign the bracelet's lift sound
	[Export] public AudioStream ThrowSound { get; set; }    // and its throw sound

	private const string Group = "bomb";
	private const int ItemPoseTicks = 12;
	
	public override int GetCount() => Inventory.Instance.GetAmmo(AmmoType.Bombs);
	
	public override void OnPress(Player player, ItemButton button)
	{
		if (BombScene == null)
			return;

		if (TryLiftBomb(player, button))
			return;

		if (player.GetTree().GetNodesInGroup(Group).Count > 0)
			return;

		if (Inventory.Instance.TrySpendAmmo(AmmoType.Bombs, 1)) {
			player.FaceDpad();
			player.BeginItemPose(ItemPoseTicks);
			Bomb bomb = BombScene.Instantiate<Bomb>();
			bomb.AddToGroup(Group);
			player.GetParent().AddChild(bomb);
			bomb.Place(player);
		}
	}
	
	private bool TryLiftBomb(Player player, ItemButton button)
	{
		if (player.InAir || player.SwordOut || player.IsCarrying)
			return false;

		Vector2 probe = ItemPowerBracelet.ProbePoint(player.GlobalPosition, player.Facing);

		foreach (Node n in player.GetTree().GetNodesInGroup(Group))
		{
			if (n is not Bomb bomb || !bomb.CanLift || !bomb.LiftArea.HasPoint(probe))
				continue;
			
			CarriedObject carried = CarriedObject.CreateFromBomb(
				player, bomb, SwordHitbox.DirectionIndex(player.Facing), LiftStageTicks);
			player.BeginCarrying(carried, button, ThrowSound);
			player.PlayOneShot(LiftSound);
			return true;
		}
		return false;
	}
}
