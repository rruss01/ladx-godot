using Godot;

public partial class Player
{
	private const int CeremonyIntroTick = 14;
	private const int CeremonyHoldTicks = 328;
	private const int CeremonySpinTicks = 32;
	private const int CeremonyRaiseTicks = 32;
	private const int CeremonyGleamTick = 6;

	private void UpdateSwordCeremony()
	{
		int t = _stateTicks;
		int spinAt = CeremonyIntroTick + CeremonyHoldTicks;
		int raiseAt = spinAt + CeremonySpinTicks;
		int endAt = raiseAt + CeremonyRaiseTicks;

		if (t == CeremonyIntroTick)
			MusicManager.Instance?.Play(MusicTrack.OverworldIntro, fade: false);

		if (t < spinAt)
		{
			ShowFrame(PoseOr("get-item", "item-down"), 0);
			_heldIcon.Position = HeldItemTop + new Vector2(0, Sink);
			return;
		}

		if (t < raiseAt)
		{
			if (t == spinAt)
			{
				_heldIcon.Visible = false;
				BeginSpinMotion();
			}

			if (_spinCounter == 0 || !StepSpin())
				ShowFrame("idle-down", 0);
			return;
		}

		if (t < endAt)
		{
			_heldIcon.Visible = true;
			_heldIcon.Position = HeldItemTop + RaisedSwordOffset + new Vector2(0, Sink);
			ShowFrame(PoseOr("sword-raise", PoseOr("get-item", "item-down")), 0);

			if (t == raiseAt + CeremonyGleamTick)
			{
				_swordAudio.PlayClink();
				SpawnFx(ClinkScene, GlobalPosition + _heldIcon.Position + SwordGleamOffset);
			}
			return;
		}

		ChangeState(PlayerState.Normal);
	}
}
