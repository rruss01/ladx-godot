using Godot;
using System;

public partial class Keese : Enemy
{
	// SIN/COS tables from LADX
	private static readonly int[] SpeedX = [14, 13, 10, 5, 0, -5, -10, 
		-13, -14, -13, -10, -5, 0, 5, 10, 13];
	private static int SpeedY(int angle) => SpeedX[(angle + 12) & 15];
	private static readonly int[] StartAngle = [12, 4, 8, 0]; // Player right, left, up, down

	private bool _flying;
	private int _flightTicks, _restTicks, _stepTicks;
	private int _angle, _turn;

	protected override void Think()
	{
		UpdateFlight();
		Animate();
	}
	
	private void UpdateFlight() {
		if (!_flying) {
			if (_restTicks > 0) { _restTicks--; return; }
			if (!PlayerWithin(32)) return;
			_angle = StartAngle[Array.IndexOf(Directions, DirectionToPlayer())];
			_turn = 1;
			_flightTicks = 80 + Random(63);
			_flying = true;
		}
		if (--_flightTicks <= 0) { _flying = false; _restTicks = 32; Speed = Vector2I.Zero; return; }
		
		if (++_stepTicks >= 10) {
			_stepTicks = 0;
			_angle = (_angle + _turn) & 15;
			Speed = new Vector2I(SpeedX[_angle], SpeedY(_angle));
			if (Random(31) == 0) _turn = Random(1) == 0 ? -1 : 1;
		}
		Move(Speed);
	}
	
	private void Animate() {
		Sprite.Frame = _flying ? (int)((Engine.GetPhysicsFrames() >> 3) & 1) : 0;
	}
}
