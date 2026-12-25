using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The gym leader's battle, played like a certain old handheld game: Crono from behind at the bottom left, the moth at the
/// top right, and FIGHT, CAT, ITEM and RUN. Crono does what he likes: told to MEOW, he uses POUNCE, and that's the end of
/// the moth. It can't be lost or run from. Everything is drawn three times its size on a small screen, with its own
/// letters (PixelFont). The words are first drafts: they're all in here.
/// </summary>
public partial class GymBattle : CanvasLayer
{
    const int W = 182, H = 139, Scale3 = 3, BoxY = 95, BugLevel = 5, Exp = 30;
    const string Bug = "GENERIMOTH", Leader = "GYM LEADER";
    static readonly Color Paper = new("f8f4f8"), Ink = new("181018"), Green = new("30a048"), Empty = new("c8c0c8");

    enum Menu { None, Main, Moves }

    readonly Main _main;
    readonly GameActor _crono = GameState.I.Actor(BattleRules.CronoId);
    readonly List<string> _moves;
    Control _canvas = null!;
    Texture2D _bugPicture = null!, _leaderPicture = null!, _cronoPicture = null!, _cracenPicture = null!;

    // What's on the screen right now.
    Menu _menu;
    int _main4, _move;
    string _text = "";
    int _shown;
    bool _arrow, _teams, _bugStands, _cronoStands, _cronoHud = true, _bugBlink;
    float _leaderX = -84, _cracenX = W + 4, _bugSunk, _bugHp = 1, _bugSize = 1, _cronoSize = 1, _bugShake, _curtain = 1, _white, _time;
    Vector2 _cronoAt;

    public GymBattle(Main main)
    {
        _main = main;
        _moves = _crono.Skills.Select(s => s.Name.ToUpperInvariant()).Take(4).ToList();
        while (_moves.Count < 4) _moves.Add("-");
        Layer = 30;
    }

    /// <summary>What it's waiting for, for tests: the message, or the menu it's showing.</summary>
    internal string Showing => _menu != Menu.None ? _menu.ToString() : _arrow ? _text : "";

    public override void _Ready()
    {
        _bugPicture = Assets.Graphic("Battlers", "Gym_Bug")!;
        _leaderPicture = Assets.Graphic("Battlers", "Gym_Leader")!;
        _cronoPicture = Assets.Graphic("Battlers", "Gym_Crono")!;
        _cracenPicture = Assets.Graphic("Battlers", "Gym_Cracen")!;
        _canvas = new GymScreen(Paint) { Size = new Vector2(W, H), Scale = new Vector2(Scale3, Scale3), Position = new Vector2(-1, 0), TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        AddChild(_canvas);
    }

    // ------------------------------------------------------------------ the battle

    public async Task Run()
    {
        await Slide(24, t => _curtain = 1 - t);
        await Slide(60, t => (_leaderX, _cracenX) = (Mathf.Lerp(-84, 100, t), Mathf.Lerp(W + 4, 8, t)));
        _teams = true;
        await Say($"{Leader}\nwants to fight!");
        _teams = false;
        _text = "";
        await Slide(20, t => _leaderX = Mathf.Lerp(100, W + 4, t));
        await Say($"{Leader} sent\nout {Bug}!", wait: false);
        _bugStands = true;
        Sound("Flash2");
        await Slide(18, t => _bugSize = Mathf.Ceil(t * 3) / 3);
        await Slide(20, _ => { });
        await Slide(20, t => _cracenX = Mathf.Lerp(8, -70, t));
        await Say("Go! CRONO!", wait: false);
        _cronoStands = true;
        await Slide(18, t => _cronoSize = Mathf.Ceil(t * 3) / 3);
        Sound("Crono_Meow1");
        await Slide(40, _ => { });

        while (true)
        {
            _text = "";
            _menu = Menu.Main;
            _main4 = await Pick(_main4, 4, 2, canCancel: false);
            _menu = Menu.None;
            if (_main4 == 1) { await Say("CRONO is the only\ncat you have!"); continue; }
            if (_main4 == 2) { await Say("CRONO bats the item\nunder the couch."); continue; }
            if (_main4 == 3) { await Say("No! There's no running\nfrom a gym battle!"); continue; }

            _menu = Menu.Moves;
            int move = await Pick(_move, 4, 1, canCancel: true);
            _menu = Menu.None;
            if (move < 0) continue;
            _move = move;
            if (_moves[move] == "-") { Sound("Buzzer1"); continue; }
            if (_moves[move] == "MEOW") break;
            await Say("CRONO isn't listening!\nA badge is required.");
        }

        // He was told to MEOW.
        await Say("CRONO\nused POUNCE!", wait: false);
        await Slide(8, t => _cronoAt = new Vector2(-6 * t, 4 * t));
        await Slide(12, t => _cronoAt = new Vector2(Mathf.Lerp(-6, 64, t), Mathf.Lerp(4, -36, t) - 20 * Mathf.Sin(t * Mathf.Pi)));
        Sound("Blow3");
        await Slide(24, t => { _bugShake = Mathf.Sin(t * 40) * 3 * (1 - t); _bugBlink = (int)(t * 8) % 2 == 1; _white = t < 0.2f ? 0.7f : 0; });
        (_bugShake, _bugBlink) = (0, false);
        await Slide(16, t => _cronoAt = new Vector2(64, -36) * (1 - t));
        await Slide(50, t => _bugHp = 1 - t);
        await Say("It's super effective!");
        Sound("Down2");
        await Slide(24, t => _bugSunk = t);
        _bugStands = false;
        await Say($"Enemy {Bug}\nfainted!");
        AudioManager.I.StopBgm();
        AudioManager.I.PlayMe(Database.I.System.VictoryMe?.ToJson());
        bool grew = _crono.GainExp(Exp);
        await Say($"CRONO gained\n{Exp} EXP. Points!");
        if (grew) { Sound("Up1"); await Say($"CRONO grew to\nlevel {_crono.Level}!"); }
        _cronoHud = false;
        await Slide(24, t => _leaderX = Mathf.Lerp(W + 4, 100, t));
        await Say($"CRACEN defeated\n{Leader}!");
        await Slide(20, t => _curtain = t);
    }

    static void Sound(string name) => AudioManager.I.PlaySe(new System.Text.Json.Nodes.JsonObject { ["name"] = name, ["volume"] = 80, ["pitch"] = 100 });

    /// <summary>Calls step with 0 to 1 over so many frames.</summary>
    async Task Slide(int frames, Action<float> step)
    {
        for (int i = 1; i <= frames; i++)
        {
            await Frame();
            step(i / (float)frames);
        }
    }

    async Task Frame()
    {
        await _main.NextFrame();
        _time++;
        _canvas.QueueRedraw();
    }

    /// <summary>Types a message into the box, faster while Confirm is held, and waits for Confirm.</summary>
    async Task Say(string text, bool wait = true)
    {
        (_text, _shown, _arrow) = (text, 0, false);
        for (int i = 0; _shown < text.Length; i++)
        {
            await Frame();
            if (Input.IsActionPressed(Controls.Confirm)) _shown += 2;
            else if (i % 2 == 0) _shown++;
        }
        if (!wait) { await Slide(20, _ => { }); return; }
        _arrow = true;
        do await Frame(); while (!Input.IsActionJustPressed(Controls.Confirm));
        AudioManager.I.PlaySystemSe(1);
        _arrow = false;
    }

    /// <summary>Moves the cursor round a menu of so many columns. -1 when cancelled.</summary>
    async Task<int> Pick(int at, int count, int columns, bool canCancel)
    {
        void Set(int to) { if (to != at) AudioManager.I.PlaySystemSe(0); at = to; if (_menu == Menu.Main) _main4 = to; else _move = to; }
        Set(at);
        while (true)
        {
            await Frame();
            if (Input.IsActionJustPressed(Controls.Down)) Set((at + columns) % count);
            else if (Input.IsActionJustPressed(Controls.Up)) Set((at - columns + count) % count);
            else if (columns > 1 && (Input.IsActionJustPressed(Controls.Left) || Input.IsActionJustPressed(Controls.Right))) Set(at ^ 1);
            else if (Input.IsActionJustPressed(Controls.Confirm)) { AudioManager.I.PlaySystemSe(1); return at; }
            else if (canCancel && Input.IsActionJustPressed(Controls.Cancel)) { AudioManager.I.PlaySystemSe(2); return -1; }
        }
    }

    // ------------------------------------------------------------------ drawing

    void Paint()
    {
        Fill(0, 0, W, H, Paper);
        if (_leaderX < W) _canvas.DrawTexture(_leaderPicture, new Vector2(Mathf.Round(_leaderX), 2));
        if (_bugStands)
        {
            if (!_bugBlink)
            {
                float sunk = Mathf.Round(_bugSunk * 56); // it slides down out of its own feet
                var size = new Vector2(56, 56 - sunk) * _bugSize;
                _canvas.DrawTextureRectRegion(_bugPicture, new Rect2(146 - size.X / 2 + Mathf.Round(_bugShake), 56 - size.Y, size), new Rect2(0, 0, 56, 56 - sunk));
            }
            Words(Bug, 8, 3);
            Words($":L{BugLevel}", 32, 12);
            Hp(8, 21, _bugHp);
            Fill(4, 14, 1, 16, Ink); Fill(4, 29, 76, 1, Ink); Fill(78, 28, 1, 1, Ink); Fill(77, 27, 1, 2, Ink);
        }
        if (_cracenX is > -64 and < W) _canvas.DrawTexture(_cracenPicture, new Vector2(Mathf.Round(_cracenX), BoxY - 56));
        if (_teams) // one each: whoever they have, in a ball
        {
            Fill(8, 14, 1, 10, Ink); Fill(8, 23, 74, 1, Ink); Ball(66, 15);
            Fill(174, 78, 1, 10, Ink); Fill(100, 87, 74, 1, Ink); Ball(108, 79);
        }
        if (_cronoStands)
        {
            var size = new Vector2(64, 56) * _cronoSize;
            _canvas.DrawTextureRect(_cronoPicture, new Rect2(new Vector2(40 - size.X / 2, BoxY - size.Y) + _cronoAt.Round(), size), false);
        }
        if (_cronoStands && _cronoHud)
        {
            Words("CRONO", 104, 57);
            Words($":L{_crono.Level}", 128, 65);
            Hp(104, 73, _crono.Hp / (float)_crono.Mhp);
            string hp = $"{_crono.Hp}/{_crono.Mhp}";
            Words(hp, 172 - hp.Length * PixelFont.Advance, 82);
            Fill(177, 68, 1, 24, Ink); Fill(98, 91, 80, 1, Ink); Fill(100, 90, 1, 1, Ink); Fill(101, 89, 1, 2, Ink);
        }

        Box(0, BoxY, W, H - BoxY);
        if (_menu == Menu.None)
        {
            Words(_text[..Math.Min(_shown, _text.Length)], 10, BoxY + 10, 17);
            if (_arrow && _time % 40 < 24) for (int i = 0; i < 3; i++) Fill(168 + i, 128 + i, 5 - i * 2, 1, Ink);
        }
        else if (_menu == Menu.Main)
        {
            Box(84, BoxY, W - 84, H - BoxY);
            string[] names = { "FIGHT", "CAT", "ITEM", "RUN" };
            for (int i = 0; i < 4; i++) Words(names[i], 100 + i % 2 * 46, BoxY + 10 + i / 2 * 17);
            Cursor(91 + _main4 % 2 * 46, BoxY + 10 + _main4 / 2 * 17);
        }
        else
        {
            Box(0, 68, 76, 30);
            Words("TYPE/", 8, 75); Words(_moves[_move] == "-" ? "" : "CAT", 22, 85);
            Box(38, BoxY, W - 38, H - BoxY);
            for (int i = 0; i < 4; i++) Words(_moves[i], 54, BoxY + 5 + i * 9);
            Cursor(45, BoxY + 5 + _move * 9);
        }

        if (_white > 0) Fill(0, 0, W, H, new Color(1, 1, 1, _white));
        if (_curtain > 0) // blinds closing from both sides, row about
            for (int y = 0; y < H; y += 8) Fill(y / 8 % 2 == 0 ? 0 : W * (1 - _curtain), y, W * _curtain, 8, Colors.Black);
    }

    void Fill(float x, float y, float w, float h, Color color) => _canvas.DrawRect(new Rect2(x, y, w, h), color);

    void Box(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, Paper);
        foreach (int i in new[] { 1, 3 })
        {
            Fill(x + i + 1, y + i, w - i * 2 - 2, 1, Ink); Fill(x + i + 1, y + h - i - 1, w - i * 2 - 2, 1, Ink);
            Fill(x + i, y + i + 1, 1, h - i * 2 - 2, Ink); Fill(x + w - i - 1, y + i + 1, 1, h - i * 2 - 2, Ink);
        }
    }

    void Hp(int x, int y, float part)
    {
        Words("HP:", x, y - 1);
        Fill(x + 21, y, 50, 5, Ink);
        Fill(x + 22, y + 1, 48, 3, Empty);
        Fill(x + 22, y + 1, Mathf.Ceil(48 * part), 3, part > 0.5f ? Green : part > 0.2f ? new Color("d8a020") : new Color("c83030"));
    }

    void Ball(int x, int y)
    {
        Fill(x + 1, y, 5, 7, Ink); Fill(x, y + 1, 7, 5, Ink);
        Fill(x + 1, y + 1, 5, 2, new Color("d03838")); Fill(x + 1, y + 4, 5, 2, Paper); Fill(x + 3, y + 3, 1, 1, Paper);
    }

    void Cursor(int x, int y) { for (int i = 0; i < 4; i++) Fill(x + i, y + i, 1, 7 - i * 2, Ink); }

    void Words(string text, int x, int y, int line = 9) => PixelFont.Draw(_canvas, text, x, y, line, Ink);
}

/// <summary>The little screen, painted by the battle.</summary>
public partial class GymScreen : Control
{
    readonly Action _paint = () => { };
    public GymScreen() { }
    public GymScreen(Action paint) => _paint = paint;
    public override void _Draw() => _paint();
}

/// <summary>Letters five dots wide and seven high, for the gym battle.</summary>
static class PixelFont
{
    public const int Advance = 7;

    /// <summary>Space to z, five columns each, the lowest bit at the top.</summary>
    static readonly byte[] Columns = Convert.FromHexString(
        "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649552250" + "0005030000" +
        "001C224100" + "0041221C00" + "14083E0814" + "08083E0808" + "0050300000" + "0808080808" + "0060600000" + "2010080402" +
        "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" +
        "3649494936" + "064949291E" + "0036360000" + "0056360000" + "0814224100" + "1414141414" + "0041221408" + "0201510906" +
        "324979413E" + "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141221C" + "7F49494941" + "7F09090901" + "3E4149497A" +
        "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F" + "7F0408107F" + "3E4141413E" +
        "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" +
        "6314081463" + "0708700807" + "6151494543" + "007F414100" + "0204081020" + "0041417F00" + "0402010204" + "4040404040" +
        "0001020400" + "2054545478" + "7F48444438" + "3844444420" + "384444487F" + "3854545418" + "087E090102" + "0C5252523E" +
        "7F08040478" + "00447D4000" + "2040443D00" + "7F10284400" + "00417F4000" + "7C04180478" + "7C08040478" + "3844444438" +
        "7C14141408" + "081414187C" + "7C08040408" + "4854545420" + "043F444020" + "3C4040207C" + "1C2040201C" + "3C4030403C" +
        "4428102844" + "0C5050503C" + "4464544C44");

    public static void Draw(CanvasItem on, string text, int x, int y, int line, Color color)
    {
        int left = x;
        foreach (char c in text)
        {
            if (c == '\n') { x = left; y += line; continue; }
            int at = (c is >= ' ' and <= 'z' ? c - ' ' : '?' - ' ') * 5;
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 7; j++)
                    if ((Columns[at + i] >> j & 1) != 0) on.DrawRect(new Rect2(x + i, y + j, 1, 1), color);
            x += Advance;
        }
    }
}
