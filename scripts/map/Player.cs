using Godot;

namespace JRPGTour;

/// <summary>The player character (RPG Maker's Game_Player).</summary>
public partial class Player : Character
{
    public Main Main = null!;
    bool _dashing;
    int _bumpDirection; // the way the player is pushing into a wall, so holding the key counts as one bump

    public override int RealMoveSpeed => MoveSpeed + (_dashing ? 1 : 0);

    public void RefreshFromParty()
    {
        var leader = GameState.I.Leader;
        SetGraphic(leader?.CharacterName ?? "", leader?.CharacterIndex ?? 0);
    }

    public override void MoveTo(int x, int y)
    {
        base.MoveTo(x, y);
        Map.GatherFollowers();
    }

    bool CanMove => !Main.IsBusy && !IsRouteForced;

    public override void UpdateFrame()
    {
        bool lastMoving = IsMoving;
        if (!IsMoving && CanMove)
        {
            _dashing = Input.IsActionPressed(Controls.Dash) && !Map.DisableDashing;
            int d = Controls.Dir4();
            if (d == 0 || MoveStraight(d)) _bumpDirection = 0;
            else CountWallBump(d);
        }
        base.UpdateFrame();
        if (!IsMoving) UpdateNonmoving(lastMoving);
    }

    /// <summary>For Axelrod's useless stats. Walking into people, doors and other events isn't a wall.</summary>
    void CountWallBump(int d)
    {
        if (d == _bumpDirection) return;
        _bumpDirection = d;
        foreach (var e in Map.EventsAt(XWith(X, d), YWith(Y, d)))
            if (e.HasPage && e.IsNormalPriority) return;
        PlaythroughStats.Add(PlaythroughStats.Walls);
    }

    void UpdateNonmoving(bool lastMoving)
    {
        if (Main.IsBusy) return;
        if (lastMoving && CheckTouchEvent()) return;
        if (CanMove && Input.IsActionJustPressed(Controls.Confirm)) CheckActionEvent();
    }

    protected override void IncreaseSteps()
    {
        base.IncreaseSteps();
        GameState.I.Steps++;
        Main.EncounterStep();
    }

    bool CheckTouchEvent() => StartMapEvents(X, Y, new[] { 1, 2 }, false);

    bool CheckActionEvent()
    {
        if (StartMapEvents(X, Y, new[] { 0 }, false)) return true;
        int x2 = XWith(X, Direction), y2 = YWith(Y, Direction);
        if (StartMapEvents(x2, y2, new[] { 0, 1, 2 }, true)) return true;
        if (!Map.IsCounter(x2, y2)) return false;
        return StartMapEvents(XWith(x2, Direction), YWith(y2, Direction), new[] { 0, 1, 2 }, true);
    }

    protected override void CheckEventTriggerTouchFront(int d)
    {
        if (Main.IsBusy) return;
        StartMapEvents(XWith(X, d), YWith(Y, d), new[] { 1, 2 }, true);
    }

    bool StartMapEvents(int x, int y, int[] triggers, bool normal)
    {
        bool started = false;
        foreach (var e in Map.EventsAt(x, y))
        {
            if (e.HasPage && System.Array.IndexOf(triggers, e.Trigger) >= 0 && e.IsNormalPriority == normal)
                started |= e.Start();
        }
        return started;
    }
}
