using Godot;

[GlobalClass]
public partial class ItemOcarina : ItemData
{
	[Export] public AudioStream NoSongSound { get; set; }

	// $D0: how long player is locked in place playing the no-song tune.
	private const int PlayTicks = 208;
	private const int PoseSwapTicks = 56;

	private const string NoSongText = "Seriously? THAT'S the only song you know?";

	public override void OnPress(Player player, ItemButton button)
	{
		if (player.InAir)
			return;
			
		if (Inventory.Instance.KnownSongs == Songs.None) {
			player.PlayOneShot(NoSongSound);

			player.BeginItemPose(PlayTicks, ticksLeft =>
			{
				int elapsed = PlayTicks - ticksLeft;

				// Alternate between frame 0 and 1 every 56 ticks.
				player.ShowFrame("ocarina", (elapsed / PoseSwapTicks) & 1);

				if (ticksLeft == 0)
					TextBox.Instance?.Open(NoSongText);
			});
			return;
		}
	}
}
