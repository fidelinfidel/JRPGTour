using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>Autoload "AudioPlayer": BGM / BGS / ME / SE playback using RPG Maker audio file objects.</summary>
public partial class AudioManager : Node
{
    public static AudioManager I { get; private set; } = null!;

    AudioStreamPlayer _bgm = null!, _bgs = null!, _me = null!;
    readonly AudioStreamPlayer[] _se = new AudioStreamPlayer[8];
    int _nextSe;
    string _bgmName = "";

    /// <summary>The BGM/BGS currently set (for save files).</summary>
    public JsonNode? CurrentBgm { get; private set; }
    public JsonNode? CurrentBgs { get; private set; }
    float _bgmResumePos;
    Tween? _bgmFade;

    public override void _EnterTree()
    {
        I = this;
        _bgm = Make("BGM");
        _bgs = Make("BGS");
        _me = Make("ME");
        _me.Finished += OnMeFinished;
        for (int i = 0; i < _se.Length; i++)
            _se[i] = Make("SE" + i);
    }

    AudioStreamPlayer Make(string name)
    {
        var p = new AudioStreamPlayer { Name = name };
        AddChild(p);
        return p;
    }

    internal static AudioStream? LoadStream(string folder, string name, bool loop)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var ext in new[] { ".ogg", ".wav", ".mp3" })
        {
            var path = $"res://assets/audio/{folder}/{name}{ext}";
            if (!ResourceLoader.Exists(path)) continue;
            var stream = GD.Load<AudioStream>(path);
            switch (stream)
            {
                case AudioStreamOggVorbis ogg: ogg.Loop = loop; break;
                case AudioStreamMP3 mp3: mp3.Loop = loop; break;
            }
            return stream;
        }
        GD.PushWarning($"Missing audio {folder}/{name}");
        return null;
    }

    static void Apply(AudioStreamPlayer p, JsonNode audio)
    {
        p.VolumeDb = Mathf.LinearToDb(Mathf.Max(audio.Int("volume"), 1) / 100f);
        p.PitchScale = Mathf.Max(audio.Int("pitch"), 50) / 100f;
    }

    /// <summary>For tests: what the music player is doing.</summary>
    internal string BgmName => _bgmName;
    internal AudioStreamPlayer BgmPlayer => _bgm;

    public void PlayBgm(JsonNode? audio) => PlayBgm(audio, null);

    /// <summary>A game's own battle track. Its name only labels it: the music is already loaded.</summary>
    public void PlayBattleTrack(BattleMusic.Track track, AudioStream stream) =>
        PlayBgm(new JsonObject { ["name"] = "battle_music/" + track.File, ["volume"] = track.Volume, ["pitch"] = 100 }, stream);

    void PlayBgm(JsonNode? audio, AudioStream? loaded)
    {
        var name = audio?.Str("name") ?? "";
        if (name == "") { StopBgm(); return; }
        CurrentBgm = audio!.DeepClone();
        _bgmFade?.Kill();
        _bgmFade = null;
        Apply(_bgm, audio!);
        if (name == _bgmName && _bgm.Playing) return;
        _bgmName = name;
        _bgm.Stream = loaded ?? LoadStream("BGM", name, true);
        if (!_me.Playing) _bgm.Play();
    }

    public void StopBgm()
    {
        _bgmFade?.Kill();
        _bgmFade = null;
        _bgmName = "";
        CurrentBgm = null;
        _bgm.Stop();
    }

    public void StopAll()
    {
        StopBgm();
        CurrentBgs = null;
        _bgs.Stop();
        _me.Stop();
    }

    public void FadeBgm(float seconds)
    {
        if (!_bgm.Playing) return;
        _bgmFade?.Kill();
        _bgmFade = CreateTween();
        _bgmFade.TweenProperty(_bgm, "volume_db", -60f, seconds);
        _bgmFade.TweenCallback(Callable.From(StopBgm));
    }

    public void PlayBgs(JsonNode? audio)
    {
        var name = audio?.Str("name") ?? "";
        if (name == "") { CurrentBgs = null; _bgs.Stop(); return; }
        CurrentBgs = audio!.DeepClone();
        Apply(_bgs, audio!);
        _bgs.Stream = LoadStream("BGS", name, true);
        _bgs.Play();
    }

    /// <summary>Music effect: pauses the BGM, then resumes it when finished.</summary>
    public void PlayMe(JsonNode? audio)
    {
        var name = audio?.Str("name") ?? "";
        if (name == "") return;
        _me.Stream = LoadStream("ME", name, false);
        if (_me.Stream == null) return;
        Apply(_me, audio!);
        if (_bgm.Playing)
        {
            _bgmResumePos = _bgm.GetPlaybackPosition();
            _bgm.Stop();
        }
        _me.Play();
    }

    void OnMeFinished()
    {
        if (_bgmName != "" && _bgm.Stream != null)
            _bgm.Play(_bgmResumePos);
    }

    public void PlaySe(JsonNode? audio)
    {
        var name = audio?.Str("name") ?? "";
        // With amnesia Crono barks, wherever a scene or a battle would have him meow.
        if ((name == "Cat" || name.StartsWith("Crono_Meow")) && GameApi.I.Flag("Amnesia")) name = "Bark";
        var stream = LoadStream("SE", name, false);
        if (stream == null) return;
        var p = _se[_nextSe];
        _nextSe = (_nextSe + 1) % _se.Length;
        Apply(p, audio!);
        p.Stream = stream;
        p.Play();
    }

    /// <summary>One of the system sounds (0 cursor, 1 ok, 2 cancel, 3 buzzer...; see SystemData.SystemSounds).</summary>
    public void PlaySystemSe(int index)
    {
        var sounds = Database.I.System.SystemSounds;
        if (index < sounds.Count) PlaySe(sounds[index]?.ToJson());
    }
}
