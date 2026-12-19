using Godot;

// A walker that wanders, stops, and sometimes shoots at Link.
//
// In the original, the Octorok, Moblin and Iron Mask all run the SAME routine,
// AnimateRoamingEnemy (03_moblin.asm). Only their sprites and projectiles differ. So the
// shared routine lives here, and each of those enemies is a small subclass.
//
// Two states:
//   Walk: move in a straight line until a wall or the timer stops it.
//   Wait: stand still; partway through, fire if Link is straight ahead; then pick a new way.
public abstract partial class RoamingEnemy : Enemy
{
	private enum State { Walk, Wait }

	private const int WalkSpeed = 8;       // $08 (RoamingEnemySpeed*PerDirection): 0.5 px per tick
	private const int HitPauseTicks = 64;  // $40: after being hit it stands still this long
	private const int FireTick = 10;       // $0A: the projectile leaves on this tick of a wait

	private State _state = State.Wait;
	private int _countdown = 16 + Random(15);  // wEntitiesTransitionCountdown
	private int _turns;                        // wEntitiesPrivateState1: every 4th turn faces Link
	private int _walkTicks;                    // wEntitiesInertia: drives the 2-frame walk

	// Draw the current pose (Facing + frame 0 or 1). Each enemy's art is laid out differently.
	protected abstract void ShowPose(int frame);

	// Fire a projectile in the Facing direction. Leave it empty for an enemy that doesn't.
	protected abstract void Fire();

	protected override void Think()
	{
		// Any hit sends it into a long wait. The original sets this every tick of the recoil,
		// so the 64 ticks really start once the knockback ends.
		if (IsRecoiling)
		{
			_state = State.Wait;
			_countdown = HitPauseTicks;
			Speed = Vector2I.Zero;
		}

		if (_countdown > 0)
			_countdown--;

		if (_state == State.Walk)
			Walk();
		else
			Wait();
	}

	private void Walk()
	{
		bool hitWall = Move(Speed);

		if (hitWall || _countdown == 0)
		{
			_countdown = 16 + Random(15);   // wait 16..31 ticks
			_state = State.Wait;
			Speed = Vector2I.Zero;
		}

		// SetEntityVariantForDirection_03: the walk frame flips every 8 ticks.
		_walkTicks++;
		ShowPose((_walkTicks >> 3) & 1);
	}

	private void Wait()
	{
		if (_countdown == 0)
		{
			_countdown = 32 + Random(31);   // walk 32..63 ticks
			_state = State.Walk;

			// Three turns are random; every fourth one heads straight for Link.
			_turns = (_turns + 1) & 3;
			Facing = _turns == 0 ? DirectionToPlayer() : Directions[Random(3)];
			Speed = Facing * WalkSpeed;
			return;
		}

		// Only fires if Link is in the direction it's already facing.
		if (_countdown == FireTick && DirectionToPlayer() == Facing)
			Fire();
	}
}
