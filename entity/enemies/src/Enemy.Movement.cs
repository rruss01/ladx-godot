using Godot;

public abstract partial class Enemy
{
	protected const float SmallReach = 5.5f;
	protected const float BigReach = 8.5f;

	protected void Slide(Vector2I speed)
	{
		_subpixel += speed;
		Vector2I whole = new(_subpixel.X >> 4, _subpixel.Y >> 4);
		_subpixel = new(_subpixel.X & 15, _subpixel.Y & 15);
		GlobalPosition += whole;
	}

	protected void SnapTo(Vector2 position)
	{
		GlobalPosition = position;
		_subpixel = Vector2I.Zero;
	}

	protected Vector2I VectorToPlayer(int speed)
	{
		int dx = Mathf.RoundToInt(Player.GlobalPosition.X - GlobalPosition.X);
		int dy = Mathf.RoundToInt(Player.GlobalPosition.Y - GlobalPosition.Y);
		int ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);

		bool xLonger = ax >= ay;
		int longer = xLonger ? ax : ay;
		int shorter = xLonger ? ay : ax;
		int minor = longer == 0 ? speed : speed * shorter / longer;

		int x = xLonger ? speed : minor;
		int y = xLonger ? minor : speed;
		return new Vector2I(dx < 0 ? -x : x, dy < 0 ? -y : y);
	}

	protected bool WallAt(Vector2I side, float reach)
	{
		Vector2 offset = new(
			side.X != 0 ? side.X * reach : 0.5f,
			side.Y != 0 ? side.Y * reach : 0.5f);

		var exclude = new Godot.Collections.Array<Rid> { GetRid() };
		if (Player != null)
			exclude.Add(Player.GetRid());

		var query = new PhysicsPointQueryParameters2D
		{
			Position = GlobalPosition + offset,
			CollisionMask = CollisionMask,
			CollideWithBodies = true,
			CollideWithAreas = false,
			Exclude = exclude,
		};
		return GetWorld2D().DirectSpaceState.IntersectPoint(query, 1).Count > 0;
	}
}
