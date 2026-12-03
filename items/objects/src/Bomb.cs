using Godot;
using System;

public partial class Bomb : CharacterBody2D
{
	[Export] public AudioStream BombSound { get; set; }
	[Export] public PackedScene ExplosionScene { get; set; }
	[Export] public AudioStream BounceSound { get; set; }   // JINGLE_BUMP
	
	public const int FuseTicks = 136;
	public const int PreExplosionFrames = 10;
	public const int TicksPerFlash = 4;

	private enum Phase { Placed, Flashing, PreExplosion }
	private Phase _phase = Phase.Placed;
	
	private int _fuse; // frames into the fuse
	private bool _isHeld = false;
	public bool CanLift => !_isHeld && _phase == Phase.Placed;
	
	public Rect2 LiftArea => new Rect2(GlobalPosition - new Vector2(8, 8), new Vector2(16, 16));
	public Texture2D CurrentTexture =>
		_sprite.SpriteFrames.GetFrameTexture(_sprite.Animation, _sprite.Frame);
		
	public void OnLifted() {
		_isHeld = true;
		Visible = false;
	}
	
	public void OnThrown() {
		_isHeld = false;
		_fuse = FuseTicks;
		_phase = Phase.Placed;
		_sprite.Frame = 0;
	}
	
	public void OnLanded(Vector2 position) {
		GlobalPosition = position;
		Visible = true;
	}

	public void OnBounced()
	{
		AudioStreamPlayer sound = new AudioStreamPlayer { Stream = BounceSound };
		sound.Finished += sound.QueueFree;
		GetParent().AddChild(sound);
		sound.Play();
	}
	
	private AnimatedSprite2D _sprite;
	
	public static int DirectionIndex(Vector2I facing) =>
		facing.X > 0 ? 0 : facing.X < 0 ? 1 : facing.Y < 0 ? 2 : 3;
	
	private static readonly Vector2[] BombOffset = {
		new Vector2(8, 0), // right
		new Vector2(-8, 0), // left
		new Vector2(0, -3), // up
		new Vector2(0, 4) // down
	};
	
	private void StartFuse() {
		_fuse = FuseTicks;
		PlayBombPlacedSound();
	}
	
	private void UpdateFuse() {
		if (_fuse > 0)
			_fuse--;
		
		if (_fuse > 48) {
			_phase = Phase.Placed;
			_sprite.Frame = 0;
		} else if (_fuse > 10) {
			_phase = Phase.Flashing;
			_sprite.Frame = (_fuse / TicksPerFlash) % 2;
		} else {
			_phase = Phase.PreExplosion;
			_sprite.Frame = 2; // pre-explode frame
		}
	}
	
	public void Place(Player player) {
		GlobalPosition = player.GlobalPosition + BombOffset[DirectionIndex(player.Facing)];
	}
	
	public override void _Ready()
	{
		StartFuse();
		
		_sprite = GetNode<AnimatedSprite2D>("Sprite");
		_sprite.Animation = "bomb";
		_sprite.Pause(); // we pick the frame ourselves so it stays in step with the physics
	}
	
	public override void _PhysicsProcess(double delta) {
		if (!_isHeld)
			UpdateFuse();
			
		if (_fuse <= 0)
			Explode();
	}
	
	private void Explode() {
		SetPhysicsProcess(false);
		
		Explosion explosion = ExplosionScene.Instantiate<Explosion>();
		explosion.AddToGroup("bomb");
		explosion.GlobalPosition = GlobalPosition;
		GetParent().AddChild(explosion);
		
		QueueFree();
	}
	
	private void PlayBombPlacedSound()
	{
		AudioStreamPlayer sound = new AudioStreamPlayer { Stream = BombSound };
		sound.Finished += sound.QueueFree;
		GetParent().AddChild(sound);
		sound.Play();
	}
}
