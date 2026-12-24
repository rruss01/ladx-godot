using Godot;

public partial class Player
{
    private bool TryRead()
    {
        if (!Input.IsActionJustPressed("button_a") && !Input.IsActionJustPressed("button_b"))
            return false;

        var query = new PhysicsPointQueryParameters2D
        {
            Position = FrontProbe,
            CollisionMask = CollisionMask,
            CollideWithBodies = true,
            CollideWithAreas = false,
            Exclude = new Godot.Collections.Array<Rid> { GetRid() },
        };
        foreach (Godot.Collections.Dictionary hit in GetWorld2D().DirectSpaceState.IntersectPoint(query, 4))
        {
            if (hit["collider"].As<GodotObject>() is IReadable readable)
            {
                readable.Read(this);
                return true;
            }
        }
        return false;
    }
}