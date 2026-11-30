using Godot;

[GlobalClass]
public partial class ItemShovel : ItemData
{
	[Export] public AudioStream ShovelSound { get; set; }
	[Export] public AudioStream ClinkSound { get; set; }

	private const int TotalTicks = 24;
	private const int DigAtTicksLeft = 8;

	// The four probe points from before, picked by facing instead of an array index
	private static Vector2 ProbeOffset(Vector2I facing) => facing switch
	{
		{ X: > 0 } => new Vector2(12, 2),
		{ X: < 0 } => new Vector2(-12, 2),
		{ Y: < 0 } => new Vector2(0, -12),
		_          => new Vector2(0, 12),
	};

	public override void OnPress(Player player, ItemButton button)
	{
		if (player.IsCarrying) return;
		if (player.InAir) return;

		player.FaceDpad();
		bool canDig = InteractiveTiles.Instance != null 
			&& InteractiveTiles.Instance.CanInteract(
					player.GlobalPosition + ProbeOffset(player.Facing), Interaction.Shovel);
		player.PlayOneShot(canDig ? ShovelSound : ClinkSound);
		player.BeginShovelPose(TotalTicks, ticksLeft =>
		{
			if (ticksLeft != DigAtTicksLeft) return;
			// Probe at dig time: the tile may have changed.
			InteractiveTiles.Instance?.TryInteract(
				player.GlobalPosition + ProbeOffset(player.Facing), Interaction.Shovel);
		});
	}
}
