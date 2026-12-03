using Godot;
using System;

public partial class ItemPegasusBoots : ItemData
{	
	public override void OnHeld(Player player, ItemButton button) => player.ChargeBoots();
	public override void OnRelease(Player player, ItemButton button) => player.ResetBoots();
	public override void Cancel(Player player) => player.ResetBoots();
}
