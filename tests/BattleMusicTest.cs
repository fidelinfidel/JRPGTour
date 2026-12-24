using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The games' own battle music, with its own list, folder and settings file: tracks, volume and loops in all three
/// formats, a missing and a broken file, bosses, several games at once, Stream-safe music from the Options screen and
/// after a restart, and the map's music coming back. The tracks are a stock song, a made tone and a silent MP3.
/// Run with a window: Godot --path . res://tests/battle_music_test.tscn
/// </summary>
public partial class BattleMusicTest : Node
{
    Main _main = null!;
    readonly List<string> _bad = new();
    string _dir = "";
    static AudioManager A => AudioManager.I;
    static TourGame Game(string name) => Database.I.Tour.Games.First(g => g.Name == name);

    public override async void _Ready()
    {
        if (OS.GetCmdlineUserArgs().Contains("--where")) // for checking a build: where it looks and what it finds
        {
            GD.Print($"WHERE {BattleMusic.Folder}: " + string.Join(", ", BattleMusic.List().Select(t => $"{t.Game.Name} = {BattleMusic.Find(t) ?? "no file"}")));
            GetTree().Quit();
            return;
        }
        _dir = Path.Combine(ProjectSettings.GlobalizePath("user://"), "battle_music_test");
        Directory.CreateDirectory(_dir);
        foreach (var f in Directory.GetFiles(_dir)) File.Delete(f);
        BattleMusic.Folder = _dir;
        BattleMusic.ListPath = Path.Combine(_dir, "list.cfg");
        Settings.FilePath = Path.Combine(_dir, "settings.cfg");
        Settings.Reload();
        MakeTracks();

        _main = GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate<Main>();
        AddChild(_main);
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3;
        await Wait(10);
        await _main.DebugLeaveTitle();
        await DebugMenu.Teleport(_main, Array.IndexOf(DebugMenu.Names, "JRPG Town"));
        await Wait(30);

        Check(Settings.StreamSafeMusic, "stream-safe is on at first");
        string normal = Database.I.System.BattleMusic!.Name;
        await Fight(normal, 0, "Suikoden");                              // has a track, but it isn't cleared
        await Fight("battle_music/cleared", 100, "Shining Force");       // cleared: plays anyway
        await Fight("Battle3", 0, "Persona 5");
        await Fight("battle_music/cleared", 100, "Suikoden", "Shining Force");

        // Off, on the Options screen, with the keys.
        var open = ControlsScreen.Open(_main);
        await Wait(5);
        await Press(Controls.Up); await Press(Controls.Up); await Shot("options_on");
        await Press(Controls.Confirm); await Shot("options_off");
        Check(!Settings.StreamSafeMusic, "Confirm turns it off");
        await Press(Controls.Left); Check(Settings.StreamSafeMusic, "Left turns it on"); await Press(Controls.Right);
        await Press(Controls.Cancel); await open; await Wait(5);
        Settings.Reload();
        Check(!Settings.StreamSafeMusic, "still off after a restart");

        await Fight("battle_music/tone.wav", 60, "Suikoden");
        await Fight(normal, 0, "Golden Sun");                            // its file is missing
        await Fight(normal, 0, "Suikoden II");                           // its file is broken
        await Fight(normal, 0, "Xenogears");                             // not in the list
        await Fight("battle_music/silence.mp3", 100, "Persona 5");
        await Fight("Battle3", 0, "Digimon World 2");                    // a boss without a track
        await Fight("battle_music/silence.mp3", 100, "Suikoden", "Persona 5");     // the boss's wins
        await Fight("Battle3", 0, "Suikoden", "Digimon World 2");
        await Fight("battle_music/tone.wav", 60, "Golden Sun", "Suikoden", "Shining Force"); // the first that can play

        await Loops();

        // Damaged settings, and a list that is damaged or gone: the safe choice and the stock music.
        File.WriteAllText(Settings.FilePath, "[music]\nstream_safe=\"maybe\"\n"); Settings.Reload();
        Check(Settings.StreamSafeMusic, "a damaged setting is on");
        File.WriteAllText(Settings.FilePath, "{{{"); Settings.Reload();
        Check(Settings.StreamSafeMusic, "a damaged file is on");
        File.WriteAllText(BattleMusic.ListPath, "[Suikoden\nfile=");
        Check(BattleMusic.For(new[] { Game("Suikoden") }) == null, "a damaged list");
        File.Delete(BattleMusic.ListPath);
        Check(BattleMusic.For(new[] { Game("Suikoden") }) == null, "no list");
        BattleMusic.ListPath = "res://data/battle_music.cfg";
        var real = new ConfigFile();
        Check(real.Load(BattleMusic.ListPath) == Error.Ok && BattleMusic.List().Count == real.GetSections().Length, "the game's own list can be read");

        foreach (var f in Directory.GetFiles(_dir)) File.Delete(f);
        GD.Print("RESULT " + (_bad.Count == 0 ? "PASS" : "FAIL " + string.Join("; ", _bad)));
        GetTree().Quit(_bad.Count);
    }

    void MakeTracks()
    {
        // Two seconds of a quiet tone, a copy of a stock song, a silent MP3 made of empty frames, and rubbish.
        const int rate = 22050;
        var pcm = new byte[rate * 2 * 2];
        for (int i = 0; i < rate * 2; i++) BitConverter.GetBytes((short)(Math.Sin(i * Math.Tau * 440 / rate) * 3000)).CopyTo(pcm, i * 2);
        new AudioStreamWav { Data = pcm, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate }.SaveToWav(Path.Combine(_dir, "tone.wav"));
        File.Copy(ProjectSettings.GlobalizePath("res://assets/audio/BGM/Battle1.ogg"), Path.Combine(_dir, "cleared.ogg"));
        var frame = new byte[417];
        new byte[] { 0xFF, 0xFB, 0x90, 0x00 }.CopyTo(frame, 0);
        File.WriteAllBytes(Path.Combine(_dir, "silence.mp3"), Enumerable.Repeat(frame, 200).SelectMany(f => f).ToArray());
        File.WriteAllText(Path.Combine(_dir, "broken.mp3"), "this is not music");
        File.WriteAllText(BattleMusic.ListPath, """
            ; a comment
            [suikoden]
            file="tone.wav"
            volume=60    ; a note after a setting
            loop_start=0.5
            loop_end=1.5
            [Shining Force]
            file="cleared"
            loop_start=1.25
            loop_end=3.5
            cleared=true
            [Golden Sun]
            file="not_here.mp3"
            [Suikoden II]
            file="broken.mp3"
            [Persona 5]
            file="silence.mp3"
            loop_start=1
            loop_end=3
            """.Replace("            ", ""));
    }

    /// Starts a battle, checks what plays, gets out with Skip grinding and checks the map's music is back.
    async Task Fight(string expected, int volume, params string[] names)
    {
        string map = A.BgmName;
        var fight = _main.RunBattle(names.Select(Game).ToList(), true, true);
        for (int i = 0; i < 4000 && _main.Battle?.LogText.Contains("What will") != true; i++) await Wait(1);
        string what = string.Join(" + ", names) + (Settings.StreamSafeMusic ? " (safe)" : "");
        GD.Print($"{what}: {A.BgmName}");
        Check(A.BgmName == expected && A.BgmPlayer.Playing && A.BgmPlayer.Stream != null, $"{what} plays {A.BgmName}, wanted {expected}");
        if (volume > 0) Check(Math.Abs(Mathf.DbToLinear(A.BgmPlayer.VolumeDb) - volume / 100f) < 0.01f, $"{what}'s volume");
        await Wait(3);
        await Press(Controls.Up); await Press(Controls.Confirm);
        for (int i = 0; i < 400 && !fight.IsCompleted; i++) await Press(Controls.Confirm);
        await Wait(5);
        Check(map != "" && A.BgmName == map && A.BgmPlayer.Playing, $"after {what} the map plays {A.BgmName}, wanted {map}");
    }

    /// Lets each format run past its loop end and checks it lands back between its loop points.
    async Task Loops()
    {
        Engine.TimeScale = 1; Engine.PhysicsTicksPerSecond = 60; // audio runs in real time
        foreach (var (name, start, end) in new[] { ("Suikoden", 0.5, 1.5), ("Shining Force", 1.25, 3.5), ("Persona 5", 1.0, 3.0) })
        {
            var (track, stream) = BattleMusic.For(new[] { Game(name) })!.Value;
            var p = new AudioStreamPlayer { Stream = stream, VolumeDb = -30 };
            AddChild(p);
            p.Play((float)(end - 0.4));
            double last = 0; int back = 0; double landed = -1, highest = 0;
            for (int i = 0; i < 90; i++)
            {
                await Wait(1);
                double at = p.GetPlaybackPosition();
                if (at < last - 0.3) { back++; if (landed < 0) landed = at; }
                highest = Math.Max(highest, at); last = at;
            }
            GD.Print($"LOOP {track.File}: jumped back {back} time(s), to {landed:0.00}, never past {highest:0.00}, playing {p.Playing}");
            Check(p.Playing && back >= 1 && landed >= start - 0.05 && landed < start + 0.25 && highest < end + 0.15, $"{track.File}'s loop");
            p.QueueFree();
        }
        Check(!GD.Load<AudioStreamOggVorbis>("res://assets/audio/BGM/Battle1.ogg").Bpm.Equals(60_000.0), "the stock song keeps its own loop");
        Engine.PhysicsTicksPerSecond = 180; Engine.TimeScale = 3;
    }

    void Check(bool ok, string what) { if (!ok) _bad.Add(what); }
    async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Press(string action)
    {
        Input.ActionPress(action);
        await Wait(2);
        Input.ActionRelease(action);
        await Wait(3);
    }

    async Task Shot(string name)
    {
        await Wait(2);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"user://battle_music_{name}.png");
    }
}
