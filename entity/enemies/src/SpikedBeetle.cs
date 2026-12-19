using Godot;

public partial class SpikedBeetle : Enemy
{
	private const int Gravity = 2;
	private const int WalkSpeed = 6;
	private const int DashSpeed = 24;
	private const int LineUpMin = -6;
	private const int LineUpMax = 3;
	private const int RestTicks = 24;
	private const int DashTicks = 255;
	private const int FlipTimer = 255;
	private const int FlipPushSpeed = 16;
	private const int FlipVelocity = 32;
	private const int ShakeBelowTicks = 96;
	private const int ShakeSpeed = 8;
	private const int RightingVelocity = 24;
	private const int MinBounce = 7;
	
	private State _state = State.Resting;
	private int _timer;
	private Vector2I _dashDirection;
	
	public SpikedBeetle() {
		MaxHealth = 1;
		ContactDamage = 1;
	}
	
	public override void _Ready() {
		base._Ready();
		IgnoresSword = true;
	}
	
	private enum State {
		Resting,
		Walking,
		Dashing,
		Flipped
	}
	
	protected override void OnShieldBash() {
		if (_state == State.Flipped) {
			base.OnShieldBash();
			return;
		}
		
		_state = State.Flipped;
		_timer = FlipTimer;
		VZ = FlipVelocity;
		Speed = Player.Facing * FlipPushSpeed;
		IgnoresSword = false;
	}
	
	protected override void Think() {
		if (_timer > 0) { _timer--; }
		if (IsRecoiling) { Speed = Vector2I.Zero; return; }
		bool hitWall = Move(Speed);
		
		UpdateHeight();
		
		switch (_state) {
			case State.Resting: UpdateResting(); break;
			case State.Walking: UpdateWalking(); break;
			case State.Dashing: UpdateDashing(hitWall); break;
			case State.Flipped: UpdateFlipped(); break;
		}
	}
	
	private void UpdateHeight() {
		Z += VZ;
		VZ -= Gravity;
		if (Z > 0)
			return;
			
		Z = 0;
		if (_state != State.Flipped) {
			VZ = 0;
			return;
		}
		
		Speed = new Vector2I(Speed.X >> 1, Speed.Y >> 1);
		VZ = ~(VZ >> 1);
		if (VZ < MinBounce) {
			VZ = 0;
			Speed = Vector2I.Zero;
		}
	}

	private void UpdateResting()
	{
		Speed = Vector2I.Zero;
		if (_timer == 0)
		{
			_timer = 48 + Random(31);
			Vector2I direction = Random(6) != 0 ? Directions[Random(3)] : DirectionToPlayer();
			Speed = direction * WalkSpeed;
			_state = State.Walking;
		}
		CheckLineUp();
	}
	private void UpdateWalking()
	{
		if (_timer == 0)
		{
			_timer = RestTicks;
			_state = State.Resting;
		}
		AnimateUpright();
		CheckLineUp();
	}
	private void UpdateDashing(bool hitWall)
	{
		if (_timer == 0 || hitWall)
		{
			_state = State.Resting;
			AnimateUpright();
			return;
		}

		Vector2I target = _dashDirection * DashSpeed;
		Speed = new Vector2I(
			Speed.X + Mathf.Sign(target.X - Speed.X),
			Speed.Y + Mathf.Sign(target.Y - Speed.Y));
		AnimateUpright();
	}
	private void UpdateFlipped()
	{
		ShowFrame(2 + (int)((Engine.GetPhysicsFrames() >> 4) & 1));

		if (_timer == 0)
		{
			_state = State.Resting;
			VZ = RightingVelocity;
			Speed = new Vector2I(0, Speed.Y);
			IgnoresSword = true;
			return;
		}

		if (_timer < ShakeBelowTicks)
			Speed = new Vector2I((_timer & 4) != 0 ? ShakeSpeed : -ShakeSpeed, Speed.Y);

	}

	private void CheckLineUp()
	{
		IgnoresSword = true;

		Vector2 d = Player.GlobalPosition - GlobalPosition;
		bool linedUp = (d.X >= LineUpMin && d.X <= LineUpMax) || (d.Y >= LineUpMin && d.Y <= LineUpMax);
		if (!linedUp)
			return;

		_dashDirection = DirectionToPlayer();
		_timer = DashTicks;
		_state = State.Dashing;
	}

	private void AnimateUpright() => ShowFrame((int)((Engine.GetPhysicsFrames() >> 4) & 1));

	private void ShowFrame(int frame)
	{
		if (Sprite != null)
			Sprite.Frame = frame;
	}
}
