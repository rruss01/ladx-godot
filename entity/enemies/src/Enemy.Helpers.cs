using Godot;

public abstract partial class Enemy
{
	public virtual MusicTrack BossMusic => MusicTrack.None;
	public bool IsIntangible => Intangible;
	public virtual bool CountsForRoomClear => true;
	protected Rect2 RoomRect => _roomRect;

	protected void StartFlash(int ticks) => _flashTicks = ticks;

	protected Vector2I DirectionTo(Vector2 point)
	{
		Vector2 d = point - GlobalPosition;
		if (Mathf.Abs(d.Y) >= Mathf.Abs(d.X))
			return d.Y < 0 ? Vector2I.Up : Vector2I.Down;
		return d.X < 0 ? Vector2I.Left : Vector2I.Right;
	}

	protected void Poof(Vector2 center) =>
		InteractiveTiles.Instance?.SpawnEffect("poof", center - new Vector2(8, 8));
}
