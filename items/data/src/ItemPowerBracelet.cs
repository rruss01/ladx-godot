// bracelet1: Power 0, LiftStageTicks 8
// bracelet2: Power 1, LiftStageTicks 4

using Godot;

[GlobalClass]
public partial class ItemPowerBracelet : ItemData
{
	// The strength of the bracelet. A tile's "p" in interactive_tiles.json is the minimum
	// Power it needs: 0 for bushes and plain rocks, 1 for the heavy rocks (bracelet 2 only).
	[Export] public int Power { get; set; } = 0;

	// How many ticks you must pull away from the object before it lifts. Original: 8
	// (3 with the Piece of Power).
	[Export] public int PullTicks { get; set; } = 8;

	// How long each of the two slow stages of the lift takes. Original: 8 for bracelet 1, 4 for bracelet 2.
	[Export] public int LiftStageTicks { get; set; } = 8;

	// Original: WAVE_SFX_LIFT_UP when the lift starts, JINGLE_FALL_DOWN when you throw.
	[Export] public AudioStream LiftSound { get; set; }
	[Export] public AudioStream ThrowSound { get; set; }

	// The one spot in front of the player that is checked for something to lift, from the original's
	// SwordAreaXForDirection / SwordAreaYForDirection. Offsets are from the CENTER of the player's sprite.
	private static readonly Vector2[] LiftProbe =
	[
		new Vector2(4.5f, 2.5f),   // right
		new Vector2(-4.5f, 2.5f),  // left
		new Vector2(0.5f, -2.5f),  // up
		new Vector2(0.5f, 8.5f),   // down
	];
	
	public static Vector2 ProbePoint(Vector2 playerPos, Vector2I facing) => 
		playerPos + LiftProbe[SwordHitbox.DirectionIndex(facing)];

	// The d-pad direction opposite to the way the player faces: the one you hold to pull.
	public static string PullAction(Vector2I facing, Player player)
	{
		if (player.Facing.X > 0) return "ui_left";
		if (player.Facing.X < 0) return "ui_right";
		return player.Facing.Y < 0 ? "ui_down" : "ui_up";
	}
	
	public override void OnHeld(Player player, ItemButton button)
	{
		if (player.InAir || player.SwordOut || player.IsCarrying || player.IsDashing)
		{
			player.ResetPull();
			return;
		}

		Vector2 probe = ProbePoint(player.GlobalPosition, player.Facing);
		Bomb bomb = FindLiftableBomb(player, probe);

		if (bomb == null && !player.IsSolidAt(probe))
		{
			player.ResetPull();
			return;
		}

		player.LockMovement();

		if (!Input.IsActionPressed(PullAction(player.Facing, player)))
		{
			player.ResetPull();
			player.ShowPose("grab", 0, "idle");
			return;
		}

		player.ShowPose("grab", 1, "idle");

		if (player.PullProgress < PullTicks)
			player.AdvancePull();
		if (player.PullProgress < PullTicks)
			return;

		bool liftable = bomb != null || (InteractiveTiles.Instance != null
			&& InteractiveTiles.Instance.CanInteract(probe, Interaction.Lift, Power));
		if (!liftable)
			return;

		int dir = SwordHitbox.DirectionIndex(player.Facing);
		CarriedObject carried = null;

		if (bomb != null)
			carried = CarriedObject.CreateFromBomb(player, bomb, dir, LiftStageTicks);
		else if (InteractiveTiles.Instance.TryLift(probe, Power, out LiftedTile tile))
			carried = CarriedObject.Create(player, tile, dir, LiftStageTicks);

		if (carried != null)
		{
			player.BeginCarrying(carried, button, ThrowSound);
			player.PlayOneShot(LiftSound);
		}
		player.ResetPull();
	}

	public override void OnRelease(Player player, ItemButton button)
	{
		player.ResetPull();
	}
	private static Bomb FindLiftableBomb(Player player, Vector2 probe)
	{
		foreach (Node n in player.GetTree().GetNodesInGroup("bomb"))
			if (n is Bomb b && b.CanLift && b.LiftArea.HasPoint(probe))
				return b;
		return null;
	}
}
