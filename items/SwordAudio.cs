using Godot;

public partial class SwordAudio : Node
{
	[Export] public AudioStream[] SwingSounds { get; set; } = new AudioStream[0];
	[Export] public AudioStream ChargedSound { get; set; }
	[Export] public AudioStream SpinAttackSound { get; set; }
	[Export] public AudioStream ClinkSound { get; set; }
	[Export] public AudioStream HollowClinkSound { get; set; }
	public void PlayClink() => Play(ClinkSound);
	public void PlayHollowClink() => Play(HollowClinkSound);

	public override void _Ready()
	{
		// Let sounds finish even if the game pauses (menu, screen scroll).
		ProcessMode = ProcessModeEnum.Always;
	}

	public void PlaySwing()
	{
		if (SwingSounds.Length == 0)
			return;

		Play(SwingSounds[(int)(GD.Randi() % (uint)SwingSounds.Length)]);
	}

	public void PlayCharged() => Play(ChargedSound);
	public void PlaySpinAttack() => Play(SpinAttackSound);

	private void Play(AudioStream stream) => Sfx.Play(stream);
}
