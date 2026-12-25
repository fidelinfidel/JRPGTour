using System;
using Godot;

namespace JRPGTour;

/// <summary>
/// A party member walking behind the leader, on maps with "party_follows" in their map file. Each one steps onto the
/// tile the one ahead has just left. They never block the way or start events, and they aren't saved: after a
/// teleport or a load they are gathered on the leader's tile and fan out again as the leader walks.
/// </summary>
public partial class PartyFollower : Character
{
    public Character Ahead = null!;
    /// <summary>Somewhere else for now: a scene is playing them with an event.</summary>
    public bool Out;

    public override int RealMoveSpeed => Map.Player.RealMoveSpeed;

    public void Gather()
    {
        MoveTo(Map.Player.X, Map.Player.Y);
        SetDirection(Map.Player.Direction);
        Hide();
    }

    public void StepTo(int x, int y)
    {
        int dx = x - X, dy = y - Y;
        if (dx == 0 && dy == 0) return;
        SetDirection(Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? 4 : 6) : dy < 0 ? 8 : 2);
        X = x; Y = y;
    }

    public override void UpdateFrame()
    {
        base.UpdateFrame();
        Hide();
    }

    /// <summary>Out of sight while standing on the same spot as the one ahead, so nobody sticks out behind Cracen.</summary>
    void Hide()
    {
        Opacity = Map.Player.Opacity;
        Transparent = Out || Map.Player.Transparent || (RealX == Ahead.RealX && RealY == Ahead.RealY);
        SyncPosition();
    }
}
