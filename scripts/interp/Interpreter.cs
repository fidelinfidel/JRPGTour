using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// Runs RPG Maker event command lists (port of Game_Interpreter). Commands run back-to-back within a
/// frame until one needs to wait (message, wait, move route, fade...), exactly like RPG Maker.
/// Unimplemented commands log a warning once and are skipped.
/// </summary>
public class Interpreter
{
    readonly Main _main;
    readonly bool _isParallel;
    readonly int _depth;
    JsonArray _list = new();
    int _index;
    int _eventId;
    int _mapId;
    readonly Dictionary<int, int> _branch = new();
    bool _stopped;
    int _runToken;
    static readonly HashSet<int> WarnedCodes = new();

    public bool Running { get; private set; }
    public int EventId => _eventId;

    public Interpreter(Main main, bool isParallel = false, int depth = 0)
    {
        _main = main;
        _isParallel = isParallel;
        _depth = depth;
    }

    public void Start(JsonArray list, int eventId) => _ = RunAsync(list, eventId);

    public void Stop() => _stopped = true;

    public async Task RunAsync(JsonArray list, int eventId)
    {
        int token = ++_runToken;
        Running = true;
        _stopped = false;
        _list = list;
        _index = 0;
        _eventId = eventId;
        _mapId = _main.Map?.MapId ?? 0;
        _branch.Clear();
        try
        {
            while (!_stopped && _index < _list.Count)
            {
                await Execute(_list[_index]!);
                if (_stopped || token != _runToken) return;
                _index++;
            }
            if (!_isParallel && _depth == 0 && SameMap)
                _main.Map!.Event(_eventId)?.Unlock();
            await _main.NextFrame();
        }
        catch (Exception e)
        {
            GD.PushError($"Event {_mapId}:{_eventId} command #{_index} failed: {e}");
        }
        finally
        {
            if (token == _runToken) Running = false;
        }
    }

    bool SameMap => _main.Map != null && _main.Map.MapId == _mapId;

    // ------------------------------------------------------------------ helpers

    JsonNode Cmd(int i) => _list[i]!;
    int CodeAt(int i) => i < _list.Count ? Cmd(i).Int("code") : 0;
    int Indent => Cmd(_index).Int("indent");

    /// <summary>Skip to the end of the current block (Game_Interpreter#command_skip).</summary>
    void Skip()
    {
        int indent = Indent;
        while (_index + 1 < _list.Count && Cmd(_index + 1).Int("indent") > indent) _index++;
    }

    int Branch(int indent) => _branch.TryGetValue(indent, out var v) ? v : -1;

    Character? GetCharacter(int param)
    {
        if (_main.Map == null) return null;
        if (param < 0) return _main.Map.Player;
        if (!SameMap) return null;
        return _main.Map.Event(param > 0 ? param : _eventId);
    }

    static int Var(int id) => GameState.I.GetVariable(id);

    static int OperateValue(int operation, int operandType, int operand)
    {
        int v = operandType == 0 ? operand : Var(operand);
        return operation == 0 ? v : -v;
    }

    IEnumerable<GameActor> ActorsFixed(int id) =>
        id == 0 ? GameState.I.Members.ToList() : new List<GameActor> { GameState.I.Actor(id) };

    IEnumerable<GameActor> ActorsEx(int type, int param) => ActorsFixed(type == 0 ? param : Var(param));

    async Task WaitFrames(int frames)
    {
        for (int i = 0; i < frames && !_stopped; i++)
            await _main.NextFrame();
    }

    async Task WaitWhile(Func<bool> condition)
    {
        while (!_stopped && condition())
            await _main.NextFrame();
    }

    void Unsupported(int code, string what)
    {
        if (WarnedCodes.Add(code))
            GD.PushWarning($"Event command {code} ({what}) is not implemented yet - skipped.");
    }

    // ------------------------------------------------------------------ commands

    async Task Execute(JsonNode cmd)
    {
        int code = cmd.Int("code");
        var p = cmd["parameters"]?.AsArray() ?? new JsonArray();
        int indent = cmd.Int("indent");
        var s = GameState.I;

        switch (code)
        {
            case 0: case 108: case 408: case 112: case 118: case 404: case 412: case 604: case 655:
                break;

            // ---- messages
            case 101: await ShowText(p); break;
            case 102: await ShowChoices(p, indent, "", "", 0, 0, 2); break;
            case 402: if (Branch(indent) != p[0].Int()) Skip(); break;
            case 403: if (Branch(indent) != 4) Skip(); break;
            case 105: await ScrollText(); break;

            // ---- flow control
            case 111: _branch[indent] = Condition(p) ? 1 : 0; if (_branch[indent] == 0) Skip(); break;
            case 411: if (Branch(indent) == 1) Skip(); break;
            case 413:
                do { _index--; } while (Cmd(_index).Int("indent") != indent);
                await _main.NextFrame(); // safety: never spin a loop without yielding
                break;
            case 113:
                while (true)
                {
                    _index++;
                    if (_index >= _list.Count - 1) return;
                    if (CodeAt(_index) == 413 && Cmd(_index).Int("indent") < indent) return;
                }
            case 115: _index = _list.Count; break;
            case 117:
                if (_depth < 100 && Database.I.CommonEvents[p[0].Int()] is { } ce)
                    await new Interpreter(_main, _isParallel, _depth + 1).RunAsync(ce["list"]!.AsArray(), _eventId);
                break;
            case 119:
                for (int i = 0; i < _list.Count; i++)
                    if (CodeAt(i) == 118 && Cmd(i)["parameters"]![0].Str() == p[0].Str()) { _index = i; break; }
                break;

            // ---- game progression
            case 121:
                for (int i = p[0].Int(); i <= p[1].Int(); i++) s.SetSwitch(i, p[2].Int() == 0);
                break;
            case 122: ControlVariables(p); break;
            case 123:
                if (_eventId > 0) s.SetSelfSwitch(_mapId, _eventId, p[0].Str(), p[1].Int() == 0);
                break;
            case 124: Unsupported(code, "timer"); break;

            // ---- party
            case 125: s.GainGold(OperateValue(p[0].Int(), p[1].Int(), p[2].Int())); break;
            case 126: GameState.GainItem(s.Items, p[0].Int(), OperateValue(p[1].Int(), p[2].Int(), p[3].Int())); break;
            case 127: GameState.GainItem(s.Weapons, p[0].Int(), OperateValue(p[1].Int(), p[2].Int(), p[3].Int())); break;
            case 128: GameState.GainItem(s.Armors, p[0].Int(), OperateValue(p[1].Int(), p[2].Int(), p[3].Int())); break;
            case 129:
                if (p[1].Int() == 0)
                {
                    if (p[2].Int() == 1) s.Actor(p[0].Int()).RecoverAll();
                    s.AddActor(p[0].Int());
                }
                else s.RemoveActor(p[0].Int());
                _main.Map?.Player.RefreshFromParty();
                break;

            // ---- movement
            case 201: await Transfer(p); break;
            case 203: SetEventLocation(p); break;
            case 205:
            {
                var c = GetCharacter(p[0].Int());
                if (c == null) break;
                c.ForceMoveRoute(p[1]!);
                if (p[1]!.Bool("wait")) await WaitWhile(() => c.IsRouteForced);
                break;
            }
            case 505: break; // move route detail lines (already part of 205)
            case 210: await WaitWhile(() => _main.Map != null && (_main.Map.Player.IsRouteForced || _main.Map.Events.Any(e => e.IsRouteForced))); break;
            case 211: if (_main.Map != null) _main.Map.Player.Transparent = p[0].Int() == 0; break;
            case 213:
            {
                var c = GetCharacter(p[0].Int());
                if (c != null)
                {
                    var balloon = _main.ShowBalloon(c, p[1].Int());
                    if (p[2].Bool()) await WaitWhile(() => GodotObject.IsInstanceValid(balloon));
                }
                break;
            }
            case 214: if (SameMap) _main.Map!.Event(_eventId)?.Erase(); break;

            // ---- screen
            case 221: await _main.FadeTo(1f, 30); break;
            case 222: await _main.FadeTo(0f, 30); break;
            case 223: _main.TintScreen(ToColor(p[0]), p[1].Int()); if (p[2].Bool()) await WaitFrames(p[1].Int()); break;
            case 224: _main.FlashScreen(ToColor(p[0]), p[1].Int()); if (p[2].Bool()) await WaitFrames(p[1].Int()); break;
            case 225: _main.Shake(p[0].Int(), p[1].Int(), p[2].Int()); if (p[3].Bool()) await WaitFrames(p[2].Int()); break;
            case 230: await WaitFrames(p[0].Int()); break;

            // ---- pictures
            case 231:
            {
                float x = p[3].Int() == 0 ? p[4].Int() : Var(p[4].Int());
                float y = p[3].Int() == 0 ? p[5].Int() : Var(p[5].Int());
                _main.Pictures.Show(p[0].Int(), p[1].Str(), p[2].Int(), x, y, p[6].Int(), p[7].Int(), p[8].Int());
                break;
            }
            case 232:
            {
                float x = p[3].Int() == 0 ? p[4].Int() : Var(p[4].Int());
                float y = p[3].Int() == 0 ? p[5].Int() : Var(p[5].Int());
                _main.Pictures.Move(p[0].Int(), p[2].Int(), x, y, p[6].Int(), p[7].Int(), p[8].Int(), p[10].Int());
                if (p[11].Bool()) await WaitFrames(p[10].Int());
                break;
            }
            case 235: _main.Pictures.Erase(p[0].Int()); break;

            // ---- audio
            case 241: AudioManager.I.PlayBgm(p[0]); break;
            case 242: AudioManager.I.FadeBgm(p[0].Int()); break;
            case 245: AudioManager.I.PlayBgs(p[0]); break;
            case 249: AudioManager.I.PlayMe(p[0]); break;
            case 250: AudioManager.I.PlaySe(p[0]); break;

            // ---- battle (not ported yet: treated as a win)
            case 301:
                Unsupported(code, "battle processing");
                _branch[indent] = 0;
                break;
            case 601: if (Branch(indent) != 0) Skip(); break;
            case 602: if (Branch(indent) != 1) Skip(); break;
            case 603: if (Branch(indent) != 2) Skip(); break;

            // ---- actors
            case 311:
            {
                int value = OperateValue(p[2].Int(), p[3].Int(), p[4].Int());
                foreach (var a in ActorsEx(p[0].Int(), p[1].Int()))
                {
                    a.Hp = Math.Clamp(a.Hp + value, p[5].Bool() ? 0 : 1, a.Mhp);
                    if (!p[5].Bool() && a.Hp < 1) a.Hp = 1;
                }
                break;
            }
            case 312:
            {
                int value = OperateValue(p[2].Int(), p[3].Int(), p[4].Int());
                foreach (var a in ActorsEx(p[0].Int(), p[1].Int())) a.Mp = Math.Clamp(a.Mp + value, 0, a.Mmp);
                break;
            }
            case 314:
                foreach (var a in ActorsEx(p[0].Int(), p[1].Int())) a.RecoverAll();
                break;
            case 320: s.Actor(p[0].Int()).Name = p[1].Str(); break;
            case 322:
            {
                var a = s.Actor(p[0].Int());
                a.CharacterName = p[1].Str();
                a.CharacterIndex = p[2].Int();
                a.FaceName = p[3].Str();
                a.FaceIndex = p[4].Int();
                _main.Map?.Player.RefreshFromParty();
                break;
            }

            // ---- system / scene
            case 134: GameState.I.SaveDisabled = p[0].Int() == 0; break;
            case 135: GameState.I.MenuDisabled = p[0].Int() == 0; break;
            case 352: await _main.OpenSaveScreen(); break;
            case 353: _stopped = true; await _main.GameOver(); break;
            case 354: _stopped = true; await _main.ReturnToTitle(); break;

            case 355:
                Unsupported(code, "script: " + p[0].Str());
                break;

            default:
                Unsupported(code, "unknown");
                break;
        }
    }

    static Color ToColor(JsonNode? tone) => tone == null
        ? new Color(0, 0, 0, 0)
        : new Color((float)tone["r"].Num() / 255f, (float)tone["g"].Num() / 255f, (float)tone["b"].Num() / 255f,
            (float)(tone["a"].Num() > 0 ? tone["a"].Num() : tone["gray"].Num()) / 255f);

    // ------------------------------------------------------------------ text

    async Task ShowText(JsonArray p)
    {
        var lines = new List<string>();
        while (CodeAt(_index + 1) == 401)
        {
            _index++;
            lines.Add(Cmd(_index)["parameters"]![0].Str());
        }
        string text = string.Join("\n", lines);
        string face = p[0].Str();
        int faceIndex = p[1].Int(), background = p[2].Int(), position = p[3].Int();
        if (CodeAt(_index + 1) == 102)
        {
            _index++;
            await ShowChoices(Cmd(_index)["parameters"]!.AsArray(), Indent, text, face, faceIndex, background, position);
            return;
        }
        await _main.Message.Show(text, face, faceIndex, background, position);
        if (CodeAt(_index + 1) != 101) _main.Message.Close();
    }

    async Task ShowChoices(JsonArray p, int indent, string text, string face, int faceIndex, int background, int position)
    {
        var choices = p[0]!.AsArray().Select(n => n.Str()).ToArray();
        int cancelType = p[1].Int();
        int result = await _main.Message.Show(text, face, faceIndex, background, position, choices, cancelType);
        _branch[indent] = result;
        _main.Message.Close();
    }

    async Task ScrollText()
    {
        var lines = new List<string>();
        while (CodeAt(_index + 1) == 405)
        {
            _index++;
            lines.Add(Cmd(_index)["parameters"]![0].Str());
        }
        for (int i = 0; i < lines.Count; i += 4)
            await _main.Message.Show(string.Join("\n", lines.Skip(i).Take(4)), "", 0, 0, 1);
        _main.Message.Close();
    }

    // ------------------------------------------------------------------ conditions / variables

    bool Condition(JsonArray p)
    {
        var s = GameState.I;
        switch (p[0].Int())
        {
            case 0: return s.GetSwitch(p[1].Int()) == (p[2].Int() == 0);
            case 1:
            {
                int v1 = Var(p[1].Int());
                int v2 = p[2].Int() == 0 ? p[3].Int() : Var(p[3].Int());
                return p[4].Int() switch
                {
                    0 => v1 == v2, 1 => v1 >= v2, 2 => v1 <= v2, 3 => v1 > v2, 4 => v1 < v2, _ => v1 != v2,
                };
            }
            case 2: return _eventId > 0 && s.GetSelfSwitch(_mapId, _eventId, p[1].Str()) == (p[2].Int() == 0);
            case 4:
            {
                var a = s.Actor(p[1].Int());
                return p[2].Int() switch
                {
                    0 => s.Party.Contains(a.Id),
                    1 => a.Name == p[3].Str(),
                    2 => a.ClassId == p[3].Int(),
                    _ => Warn(false, "actor condition type " + p[2].Int()),
                };
            }
            case 6: return GetCharacter(p[1].Int())?.Direction == p[2].Int();
            case 7:
                return p[2].Int() switch { 0 => s.Gold >= p[1].Int(), 1 => s.Gold <= p[1].Int(), _ => s.Gold < p[1].Int() };
            case 8: return GameState.ItemCount(s.Items, p[1].Int()) > 0;
            case 9: return GameState.ItemCount(s.Weapons, p[1].Int()) > 0;
            case 10: return GameState.ItemCount(s.Armors, p[1].Int()) > 0;
            case 11:
                return p[1].Int() switch
                {
                    2 => Input.IsActionPressed(Controls.Down), 4 => Input.IsActionPressed(Controls.Left),
                    6 => Input.IsActionPressed(Controls.Right), 8 => Input.IsActionPressed(Controls.Up),
                    11 => Input.IsActionPressed(Controls.Dash), 12 => Input.IsActionPressed(Controls.Cancel),
                    13 => Input.IsActionPressed(Controls.Confirm), _ => false,
                };
            default: return Warn(false, "condition type " + p[0].Int());
        }
    }

    static bool Warn(bool value, string what)
    {
        GD.PushWarning($"Conditional branch: {what} not implemented yet");
        return value;
    }

    void ControlVariables(JsonArray p)
    {
        int value = p[3].Int() switch
        {
            0 => p[4].Int(),
            1 => Var(p[4].Int()),
            2 => p[4].Int() + (int)(GD.Randi() % (uint)Math.Max(1, p[5].Int() - p[4].Int() + 1)),
            3 => GameData(p[4].Int(), p[5].Int(), p.Count > 6 ? p[6].Int() : 0),
            _ => 0,
        };
        for (int i = p[0].Int(); i <= p[1].Int(); i++)
        {
            int old = Var(i);
            int result = p[2].Int() switch
            {
                0 => value,
                1 => old + value,
                2 => old - value,
                3 => old * value,
                4 => value != 0 ? old / value : old,
                _ => value != 0 ? old % value : old,
            };
            GameState.I.SetVariable(i, Math.Clamp(result, -99_999_999, 99_999_999));
        }
    }

    int GameData(int type, int p1, int p2)
    {
        var s = GameState.I;
        switch (type)
        {
            case 0: return GameState.ItemCount(s.Items, p1);
            case 1: return GameState.ItemCount(s.Weapons, p1);
            case 2: return GameState.ItemCount(s.Armors, p1);
            case 3:
            {
                var a = s.Actor(p1);
                return p2 switch { 0 => a.Level, 2 => a.Hp, 3 => a.Mp, 4 => a.Mhp, 5 => a.Mmp, _ => a.Param(p2 - 4) };
            }
            case 5:
            {
                var c = GetCharacter(p1);
                if (c == null) return 0;
                return p2 switch { 0 => c.X, 1 => c.Y, 2 => c.Direction, 3 => (int)c.GlobalPosition.X, _ => (int)c.GlobalPosition.Y };
            }
            case 6: return p1 < s.Party.Count ? s.Party[p1] : 0;
            case 7:
                return p1 switch
                {
                    0 => _main.Map?.MapId ?? 0,
                    1 => s.Party.Count,
                    2 => s.Gold,
                    3 => s.Steps,
                    4 => (int)(Time.GetTicksMsec() / 1000),
                    _ => 0,
                };
        }
        return 0;
    }

    // ------------------------------------------------------------------ transfer

    async Task Transfer(JsonArray p)
    {
        int mapId, x, y;
        if (p[0].Int() == 0) { mapId = p[1].Int(); x = p[2].Int(); y = p[3].Int(); }
        else { mapId = Var(p[1].Int()); x = Var(p[2].Int()); y = Var(p[3].Int()); }
        await _main.Transfer(mapId, x, y, p[4].Int(), p[5].Int());
    }

    void SetEventLocation(JsonArray p)
    {
        var c = GetCharacter(p[0].Int());
        if (c == null) return;
        if (p[1].Int() == 0) c.MoveTo(p[2].Int(), p[3].Int());
        else if (p[1].Int() == 1) c.MoveTo(Var(p[2].Int()), Var(p[3].Int()));
        else if (GetCharacter(p[2].Int()) is { } other)
        {
            int ox = other.X, oy = other.Y;
            other.MoveTo(c.X, c.Y);
            c.MoveTo(ox, oy);
        }
        if (p[4].Int() > 0) c.SetDirection(p[4].Int());
    }
}
