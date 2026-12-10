using Godot;

public partial class Sfx : Node
{
	private static Sfx _instance;
	public override void _Ready()
	{
		_instance = this;
		ProcessMode = ProcessModeEnum.Always;   // keeps playing through scroll/menu pauses
	}

	public static AudioStreamPlayer Play(AudioStream stream, float pitch = 1f)
	{
		if (stream == null || _instance == null) return null;
		var p = new AudioStreamPlayer { Stream = stream, Bus = "SFX", PitchScale = pitch };
		p.Finished += p.QueueFree;
		_instance.AddChild(p);
		p.Play();
		return p;
	}
}
