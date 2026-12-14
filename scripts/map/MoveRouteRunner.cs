using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>Executes an RPG Maker move route (RPG::MoveRoute) on a character, one command per stop frame.</summary>
public class MoveRouteRunner
{
    readonly Character _c;
    readonly JsonArray _list;
    readonly bool _repeat, _skippable;
    int _index;
    int _wait;

    public MoveRouteRunner(Character c, JsonNode route)
    {
        _c = c;
        _list = route["list"]?.AsArray() ?? new JsonArray();
        _repeat = route.Bool("repeat");
        _skippable = route.Bool("skippable");
    }

    /// <summary>Runs one step. Returns true once a non-repeating route has finished.</summary>
    public bool Step()
    {
        if (_wait > 0) { _wait--; return false; }
        if (_index >= _list.Count)
        {
            if (!_repeat || _list.Count <= 1) return true;
            _index = 0;
        }
        var cmd = _list[_index]!;
        int code = cmd.Int("code");
        var p = cmd["parameters"]!.AsArray();
        if (code == 0)
        {
            if (_repeat) { _index = 0; return false; }
            return true;
        }
        bool ok = Execute(code, p);
        if (ok || _skippable) _index++;
        return false;
    }

    bool Execute(int code, JsonArray p)
    {
        var c = _c;
        var player = c.Map.Player;
        switch (code)
        {
            case 1: return c.MoveStraight(2);
            case 2: return c.MoveStraight(4);
            case 3: return c.MoveStraight(6);
            case 4: return c.MoveStraight(8);
            case 5: return c.MoveDiagonal(4, 2);
            case 6: return c.MoveDiagonal(6, 2);
            case 7: return c.MoveDiagonal(4, 8);
            case 8: return c.MoveDiagonal(6, 8);
            case 9: c.MoveRandom(); return true;
            case 10: c.MoveToward(player); return true;
            case 11: c.MoveAway(player); return true;
            case 12: return c.MoveStraight(c.Direction);
            case 13:
            {
                int last = c.Direction;
                bool fix = c.DirectionFix;
                c.DirectionFix = true;
                bool moved = c.MoveStraight(Character.Reverse(last), false);
                c.DirectionFix = fix;
                return moved;
            }
            case 14: c.Jump(p[0].Int(), p[1].Int()); return true;
            case 15: _wait = p[0].Int() - 1; return true;
            case 16: c.SetDirection(2); return true;
            case 17: c.SetDirection(4); return true;
            case 18: c.SetDirection(6); return true;
            case 19: c.SetDirection(8); return true;
            case 20: c.SetDirection(c.Direction switch { 2 => 4, 4 => 8, 6 => 2, _ => 6 }); return true;
            case 21: c.SetDirection(c.Direction switch { 2 => 6, 4 => 2, 6 => 8, _ => 4 }); return true;
            case 22: c.SetDirection(Character.Reverse(c.Direction)); return true;
            case 23:
                c.SetDirection(GD.Randi() % 2 == 0
                    ? c.Direction switch { 2 => 4, 4 => 8, 6 => 2, _ => 6 }
                    : c.Direction switch { 2 => 6, 4 => 2, 6 => 8, _ => 4 });
                return true;
            case 24: c.SetDirection(2 + (int)(GD.Randi() % 4) * 2); return true;
            case 25: c.TurnToward(player); return true;
            case 26: c.TurnAway(player); return true;
            case 27: GameState.I.SetSwitch(p[0].Int(), true); return true;
            case 28: GameState.I.SetSwitch(p[0].Int(), false); return true;
            case 29: c.MoveSpeed = p[0].Int(); return true;
            case 30: c.MoveFrequency = p[0].Int(); return true;
            case 31: c.WalkAnime = true; return true;
            case 32: c.WalkAnime = false; return true;
            case 33: c.StepAnime = true; return true;
            case 34: c.StepAnime = false; return true;
            case 35: c.DirectionFix = true; return true;
            case 36: c.DirectionFix = false; return true;
            case 37: c.Through = true; return true;
            case 38: c.Through = false; return true;
            case 39: c.Transparent = true; return true;
            case 40: c.Transparent = false; return true;
            case 41: c.SetGraphic(p[0].Str(), p[1].Int()); return true;
            case 42: c.Opacity = p[0].Int(); return true;
            case 43: return true; // blend type: not supported yet
            case 44: AudioManager.I.PlaySe(p[0]); return true;
            case 45: GD.PushWarning($"Move route script not supported: {p[0].Str()}"); return true;
        }
        return true;
    }
}
