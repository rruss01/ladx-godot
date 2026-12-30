using Godot;

public partial class Player
{
    private const int TeleportTicks = 80;
    private static readonly Vector2I[] SpinOrder = { Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up };

    private Vector2 _teleportCenter;
    private string _teleportMap;
    private Vector2I _teleportRoom;
    private Vector2I _teleportPosition;
    private bool _teleportSent;

    public void StartTeleport(Vector2 center, string map, Vector2I room, Vector2I position)
    {
        _teleportSent = false;
        _teleportCenter = center;
        _teleportMap = map;
        _teleportRoom = room;
        _teleportPosition = position;
        ChangeState(PlayerState.Teleporting);
        _invincibleTicks = TeleportTicks;
        PlayOneShot(TeleportSound);
    }

    private void UpdateTeleporting()
    {
        if (_teleportSent)
        {
            if (MapManager.Instance?.InTransition ?? false)
                return;
            _facing = Vector2I.Down;
            ChangeState(PlayerState.Normal);
            return;
        }

        GlobalPosition = _teleportCenter;
        _facing = SpinOrder[(Engine.GetPhysicsFrames() >> 3) & 3];
        _sprite.Play("walk-" + FacingDirection());
        _sprite.FlipH = _facing.X < 0;

        int fadeFrames = MapManager.Instance?.FadeOutFrames ?? 16;
        if (_stateTicks >= TeleportTicks - fadeFrames)
        {
            _teleportSent = true;
            MapManager.Instance?.GoTo(_teleportMap, _teleportRoom, _teleportPosition, silent: true); 
        }
    }
}