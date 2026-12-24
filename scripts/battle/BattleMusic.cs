using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;

namespace JRPGTour;

/// <summary>
/// The tour games' own battle tracks, listed in data/battle_music.cfg (read again for every battle, so edits count at
/// once). The files are looked for in the battle_music folder, which is kept off GitHub and out of Godot's sight, then in
/// assets/audio/BGM. How to add one: battle_music/HOW TO ADD MUSIC.md.
/// </summary>
public static class BattleMusic
{
    /// <summary>One entry of the list. Loop points are in seconds; a LoopEnd of 0 is the end of the file.</summary>
    public record Track(TourGame Game, string File, int Volume, float LoopStart, float LoopEnd, bool Cleared);

    // Tests point these somewhere else.
    internal static string ListPath = "res://data/battle_music.cfg";
    /// <summary>Next to the project's files, or next to the exe in a build that was made with the tracks.</summary>
    internal static string Folder = OS.HasFeature("template")
        ? Path.Combine(OS.GetExecutablePath().GetBaseDir(), "battle_music")
        : ProjectSettings.GlobalizePath("res://battle_music");

    static readonly string[] Extensions = { ".ogg", ".mp3", ".wav" };

    public static List<Track> List()
    {
        var tracks = new List<Track>();
        var list = new ConfigFile();
        var error = list.Load(ListPath);
        if (error != Error.Ok) { GD.PushWarning($"Couldn't read {ListPath} ({error}): battles use the stock music."); return tracks; }
        foreach (var name in list.GetSections())
        {
            var game = Database.I.Tour.Games.FirstOrDefault(g => Keys.Normalize(g.Name) == Keys.Normalize(name));
            if (game == null) { GD.PushWarning($"{ListPath}: no tour game is called \"{name}\"."); continue; }
            float Number(string key, float normal) =>
                list.GetValue(name, key, normal) is { VariantType: Variant.Type.Int or Variant.Type.Float } v ? Math.Max(0, v.AsSingle()) : normal;
            tracks.Add(new Track(game, list.GetValue(name, "file", "").AsString().Trim(), Math.Min(100, (int)Number("volume", 100)),
                Number("loop_start", 0), Number("loop_end", 0),
                list.GetValue(name, "cleared", false) is { VariantType: Variant.Type.Bool } c && c.AsBool()));
        }
        return tracks;
    }

    /// <summary>Whether the Stream-safe music option lets it play.</summary>
    public static bool Allowed(Track t) => t.Cleared || !Settings.StreamSafeMusic;

    /// <summary>
    /// The track for a fight and its loaded music, or null for the stock theme. A boss's track wins (and a boss without
    /// one keeps the boss theme); otherwise it's the first enemy that has one. Tracks that are missing, unreadable or not
    /// allowed by the option are passed over.
    /// </summary>
    public static (Track track, AudioStream stream)? For(IReadOnlyList<TourGame> games)
    {
        var tracks = List();
        var boss = games.FirstOrDefault(BattleRules.IsBoss);
        foreach (var game in boss != null ? new[] { boss } : games)
            if (tracks.FirstOrDefault(t => t.Game == game) is { } track && Allowed(track) && Load(track) is { } stream) return (track, stream);
        return null;
    }

    /// <summary>The file on this computer, or null. The extension can be left out of the list.</summary>
    public static string? Find(Track t)
    {
        if (t.File == "" || t.File.GetFile() != t.File) return null; // just a name: no folders
        foreach (var name in Extensions.Contains(Path.GetExtension(t.File).ToLowerInvariant()) ? new[] { t.File } : Extensions.Select(e => t.File + e))
        {
            var path = Path.Combine(Folder, name);
            if (File.Exists(path)) return path;
            if (ResourceLoader.Exists("res://assets/audio/BGM/" + name)) return "res://assets/audio/BGM/" + name;
        }
        return null;
    }

    static AudioStream? Load(Track t)
    {
        if (Find(t) is not { } path) return null;
        AudioStream? stream;
        // A copy, so its loop doesn't stay on the stock track of the same name.
        if (path.StartsWith("res://")) stream = GD.Load<AudioStream>(path)?.Duplicate() as AudioStream;
        else stream = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".ogg" => AudioStreamOggVorbis.LoadFromFile(path),
            ".mp3" => AudioStreamMP3.LoadFromFile(path),
            _ => AudioStreamWav.LoadFromFile(path),
        };
        float length = (float)(stream?.GetLength() ?? 0);
        if (stream == null || length <= 0) { GD.PushWarning($"Battle music: {path} isn't a file Godot can play."); return null; }
        float start = t.LoopStart < length ? t.LoopStart : 0, end = t.LoopEnd > start && t.LoopEnd < length ? t.LoopEnd : 0;
        switch (stream)
        {
            // These loop at a beat count, so thousandths of a second stand in for beats.
            case AudioStreamOggVorbis ogg:
                ogg.Loop = true; ogg.LoopOffset = start;
                ogg.Bpm = end > 0 ? 60_000 : 0; ogg.BeatCount = (int)(end * 1000);
                break;
            case AudioStreamMP3 mp3:
                mp3.Loop = true; mp3.LoopOffset = start;
                mp3.Bpm = end > 0 ? 60_000 : 0; mp3.BeatCount = (int)(end * 1000);
                break;
            case AudioStreamWav wav:
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = (int)(start * wav.MixRate); wav.LoopEnd = (int)((end > 0 ? end : length) * wav.MixRate);
                break;
        }
        return stream;
    }
}
