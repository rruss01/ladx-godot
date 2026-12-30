using Godot;
 
// Attach to a Camera2D that is a SIBLING of the player (not a child),
// then assign the player to "Target" in the Inspector.
//
// The camera sits still on a fixed grid of "rooms". When the target's body
// crosses a room edge, the whole tree is paused and the camera scrolls in
// fixed pixel steps to the neighboring room. Then the game resumes.
public partial class ScreenScroller : Camera2D
{
	[Signal] public delegate void RoomChangedEventHandler(Vector2I room);
	[Signal] public delegate void ScrollStartedEventHandler(Vector2I nextRoom); 

	[Export] public Node2D Target { get; set; }
	[Export] public WarpManager Warps { get; set; }

	// Visible play area per room (the HUD covers the rest of the 160x144 screen).
	[Export] public Vector2I RoomSize { get; set; } = new Vector2I(160, 128);
 
	// Half the size of the target's body, measured from the node's origin
	// (assumes the origin is at the center). A 16x16 sprite = (8, 8).
	// The scroll triggers when this box pokes past a room edge, so Link
	// never ends up half-hidden under the HUD.
	[Export] public Vector2I TargetHalfSize { get; set; } = new Vector2I(8, 8);
 
	// Pixels the camera moves per physics tick during a scroll.
	[Export] public int ScrollSpeed { get; set; } = 4;
 
	// Distance from the new room's edge to the target's CENTER after a scroll.
	// Keep this >= TargetHalfSize, or the target lands partly outside the room
	// and immediately triggers another scroll.
	[Export] public int EdgeInset { get; set; } = 8;
 
	// Rooms outside this grid range are ignored (no scrolling into the void).
	[Export] public Vector2I MinRoom { get; set; } = Vector2I.Zero;
	[Export] public Vector2I MaxRoom { get; set; } = new Vector2I(15, 15);
 
	public Vector2I CurrentRoom => _room;
 
	private Vector2I _room;
	private Vector2I _nextRoom;
	private bool _scrolling;
	private int _ticks;
	private int _totalTicks;
	private Vector2 _camFrom, _camTo;
	private Vector2 _targetFrom, _targetTo;

	private static readonly int[] ShakeOffsets = [0, 2, 0, -2];
	private int _shakeTicks;
	private bool _shakeVertical;

	public void Shake(int ticks, bool vertical)
	{
		_shakeTicks = ticks;
		_shakeVertical = vertical;
	}

	private void UpdateShake()
	{
		// The original decrements first, then indexes. For 32 ticks that gives -2, 0, +2, 0, ...
		if (_shakeTicks <= 0 || _scrolling) { Offset = Vector2.Zero; return; }
		_shakeTicks--;
		int o = ShakeOffsets[_shakeTicks & 3];
		Offset = _shakeVertical ? new Vector2(0, o) : new Vector2(o, 0);
	}
 
	public override void _Ready()
	{
		// Keep running while the rest of the game is paused.
		ProcessMode = ProcessModeEnum.Always;
 
		// Position now means "top-left corner of the view", so room origins line up.
		AnchorMode = AnchorModeEnum.FixedTopLeft;
		PositionSmoothingEnabled = false;
 
		SnapToTarget();
	}
 
	// Called by MapManager when a different map is loaded.
	public void SetBounds(Vector2I minRoom, Vector2I maxRoom, Vector2I roomSize)
	{
		MinRoom = minRoom;
		MaxRoom = maxRoom;
		RoomSize = roomSize;
	}
 
	// Jump straight to the room containing the target, with no scroll.
	// Call this after warps, stairs, or respawns.
	public void SnapToTarget()
	{
		(Target as Player)?.ResetBoots();
		_room = RoomOf(Target.GlobalPosition);
		GlobalPosition = RoomOrigin(_room);
		EmitSignal(SignalName.RoomChanged, _room);
	}
 
	// Instantly moves the target to another room, with no scroll.
	public void Warp(int roomX, int roomY, int? screenX = null, int? screenY = null)
	{
		if (_scrolling)
			return; // a scroll is already in charge of the camera and the target
 
		Vector2I room = new Vector2I(roomX, roomY);
		if (!InBounds(room))
		{
			GD.PushWarning($"ScreenScroller.Warp: room {room} is outside {MinRoom} to {MaxRoom}.");
			return;
		}
 
		// Where the target is on screen right now (relative to the current room's corner).
		Vector2 current = Target.GlobalPosition - RoomOrigin(_room);
 
		// Clamp so the target's whole body stays inside the room; otherwise the edge check
		// would start a scroll on the very next tick.
		Vector2 local = new Vector2(
			Mathf.Clamp(screenX ?? current.X, TargetHalfSize.X, RoomSize.X - TargetHalfSize.X),
			Mathf.Clamp(screenY ?? current.Y, TargetHalfSize.Y, RoomSize.Y - TargetHalfSize.Y));
 
		// Move the target first, THEN snap, so the camera and collision pick the new room.
		Target.GlobalPosition = (RoomOrigin(room) + local).Round();
		SnapToTarget();
	}
 
	public override void _PhysicsProcess(double delta)
	{
		UpdateShake();

		if (_scrolling)
		{
			StepScroll();
			return;
		}
		
		bool hopping = Target is Player h && h.IsLedgeHopping;
		bool bouncing = Target is Player p && (p.IsBouncing || p.InAir) && !hopping;
		if (bouncing || (Warps != null && Warps.IsInWarp(Target.GlobalPosition, TargetHalfSize)))
		{
			HoldInsideRoom();
			return;
		}
 
		Vector2I dir = CrossedDirection(Target.GlobalPosition.Round());
 
		// One axis at a time; if both are crossed, horizontal goes first
		if (dir.X != 0)
			dir.Y = 0;
 
		if (dir != Vector2I.Zero && InBounds(_room + dir))
			StartScroll(dir);
	}
	
	private void HoldInsideRoom()
	{
		Vector2 origin = RoomOrigin(_room);
		Vector2 p = Target.GlobalPosition;
	
		Vector2 lo = TargetHalfSize, hi = TargetHalfSize;
		if (Target is Player player)
		{
			Rect2 body = player.BodyRect();
			lo = p - body.Position;
			hi = body.End - p;
		}
	
		p.X = Mathf.Clamp(p.X, origin.X + lo.X, origin.X + RoomSize.X - hi.X);
		p.Y = Mathf.Clamp(p.Y, origin.Y + lo.Y, origin.Y + RoomSize.Y - hi.Y);
		Target.GlobalPosition = p;
	}
 
	// Which way has the target's body poked past the current room's edge?
	// Strict comparisons: touching the edge is fine, crossing it is not.
	private Vector2I CrossedDirection(Vector2 p)
	{
		Vector2 origin = RoomOrigin(_room);
		Vector2I dir = Vector2I.Zero;
 
		if (p.X - TargetHalfSize.X < origin.X)
			dir.X = -1;
		else if (p.X + TargetHalfSize.X > origin.X + RoomSize.X)
			dir.X = 1;
 
		if (p.Y - TargetHalfSize.Y < origin.Y)
			dir.Y = -1;
		else if (p.Y + TargetHalfSize.Y > origin.Y + RoomSize.Y)
			dir.Y = 1;
 
		return dir;
	}
 
	private void StartScroll(Vector2I dir)
	{
		(Target as Player)?.ResetBoots();
		_nextRoom = _room + dir;
		_camFrom = GlobalPosition;
		_camTo = RoomOrigin(_nextRoom);
 
		// Move the target into the new room (only on the crossing axis).
		Vector2 origin = _camTo;
		Vector2 p = Target.GlobalPosition;
		_targetFrom = p;
		_targetTo = p;
		if (dir.X != 0)
			_targetTo.X = Mathf.Clamp(p.X, origin.X + EdgeInset, origin.X + RoomSize.X - EdgeInset);
		if (dir.Y != 0)
			_targetTo.Y = Mathf.Clamp(p.Y, origin.Y + EdgeInset, origin.Y + RoomSize.Y - EdgeInset);
 
		int distance = dir.X != 0 ? RoomSize.X : RoomSize.Y;
		_totalTicks = Mathf.Max(1, Mathf.CeilToInt((float)distance / ScrollSpeed));
		_ticks = 0;
		_scrolling = true;
		EmitSignal(SignalName.ScrollStarted, _nextRoom);
 
		GetTree().Paused = true; // freezes the player, enemies, everything but this camera
	}
 
	private void StepScroll()
	{
		_ticks++;
		float t = (float)_ticks / _totalTicks;
 
		// Round so both camera and target always land on whole pixels.
		GlobalPosition = _camFrom.Lerp(_camTo, t).Round();
		Target.GlobalPosition = _targetFrom.Lerp(_targetTo, t).Round();
 
		if (_ticks >= _totalTicks)
		{
			_room = _nextRoom;
			_scrolling = false;
			EmitSignal(SignalName.RoomChanged, _room); // listeners update first...
			GetTree().Paused = false;                  // ...then the game resumes
		}
	}
 
	private Vector2I RoomOf(Vector2 worldPos)
	{
		// FloorToInt (not a plain cast) so negative coordinates land in the right room.
		return new Vector2I(
			Mathf.FloorToInt(worldPos.X / RoomSize.X),
			Mathf.FloorToInt(worldPos.Y / RoomSize.Y));
	}
 
	private Vector2 RoomOrigin(Vector2I room)
	{
		return new Vector2(room.X * RoomSize.X, room.Y * RoomSize.Y);
	}
 
	private bool InBounds(Vector2I room)
	{
		return room.X >= MinRoom.X && room.X <= MaxRoom.X
			&& room.Y >= MinRoom.Y && room.Y <= MaxRoom.Y;
	}
}
