using Godot;

public partial class Player
{
	private bool _gelGrabbedThisTick;
	private bool _gelClinging;

	public void GrabbedByGel() => _gelGrabbedThisTick = true;

	private void UpdateGelCling()
	{
		_gelClinging = _gelGrabbedThisTick;
		_gelGrabbedThisTick = false;
	}

	private bool GelSlowsThisTick() => _gelClinging && (Engine.GetPhysicsFrames() & 3) != 0;
}
