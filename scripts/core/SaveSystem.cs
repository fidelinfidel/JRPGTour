using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>Everything written to a save slot (RPG Maker's DataManager.make_save_contents).</summary>
public class SaveData
{
    public int Version = 1;

    // Header shown in the save/load list
    public string SavedAt = "";
    public string MapName = "";
    public long PlaytimeFrames;
    public List<CharacterGraphic> PartyGraphics = new();

    // Game state (GameState)
    public Dictionary<int, bool> Switches = new();
    public Dictionary<int, int> Variables = new();
    public Dictionary<string, bool> Flags = new();
    public Dictionary<string, int> Counters = new();
    public List<string> SelfSwitches = new();
    public List<GameActor> Actors = new();
    public List<int> Party = new();
    public Dictionary<string, int> Items = new();
    public List<int> Dex = new();
    public List<string> GagsSeen = new();
    public List<Stat> NextBattleBuffs = new();
    public Dictionary<string, ModRecord> Moderated = new();
    public int Gold, Steps, SaveCount, Followers, LoveOfJrpgs;
    public bool SaveDisabled, MenuDisabled;

    // Map
    public int MapId;
    public CharacterSave Player = new();
    public List<CharacterSave> Events = new();

    // Screen / audio
    public AudioSave? Bgm, Bgs;
    public float Brightness;
    public float[] Tint = { 1, 1, 1 };
    public List<PictureSave> Pictures = new();
}

public class CharacterGraphic
{
    public string Name = "";
    public int Index;
}

public class CharacterSave
{
    public int Id, X, Y, Direction = 2, Opacity = 255, TileId, CharacterIndex;
    public string CharacterName = "";
    public bool Transparent, Through, Erased;
}

public class AudioSave
{
    public string Name = "";
    public int Volume = 100, Pitch = 100;

    public static AudioSave? From(JsonNode? audio) =>
        audio == null || audio.Str("name") == "" ? null
            : new AudioSave { Name = audio.Str("name"), Volume = audio.Int("volume"), Pitch = audio.Int("pitch") };

    public JsonObject ToJson() => new() { ["name"] = Name, ["volume"] = Volume, ["pitch"] = Pitch };
}

public class PictureSave
{
    public int Number, Origin, ZoomX = 100, ZoomY = 100, Opacity = 255;
    public string Name = "";
    public float X, Y;
}

/// <summary>Reads and writes save slots in user://saves/ (16 slots, like RPG Maker).</summary>
public static class SaveSystem
{
    public const int MaxSlots = 16;
    const string Dir = "user://saves";

    static readonly JsonSerializerOptions Options = new() { IncludeFields = true, WriteIndented = true };

    static string SlotPath(int slot) => $"{Dir}/save{slot + 1:00}.json";

    public static bool Exists(int slot) => FileAccess.FileExists(SlotPath(slot));

    public static bool AnyExists()
    {
        for (int i = 0; i < MaxSlots; i++)
            if (Exists(i)) return true;
        return false;
    }

    public static bool Write(int slot, SaveData data)
    {
        DirAccess.MakeDirRecursiveAbsolute(Dir);
        // Write to a temp file first so a crash mid-save can't corrupt the existing slot.
        string path = SlotPath(slot), tmp = path + ".tmp";
        using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
        {
            if (f == null)
            {
                GD.PushError($"Cannot write {tmp}: {FileAccess.GetOpenError()}");
                return false;
            }
            f.StoreString(JsonSerializer.Serialize(data, Options));
        }
        var err = DirAccess.RenameAbsolute(tmp, path);
        if (err != Error.Ok)
        {
            GD.PushError($"Cannot save to {path}: {err}");
            return false;
        }
        return true;
    }

    public static SaveData? Read(int slot)
    {
        if (!Exists(slot)) return null;
        try
        {
            using var f = FileAccess.Open(SlotPath(slot), FileAccess.ModeFlags.Read);
            var data = JsonSerializer.Deserialize<SaveData>(f.GetAsText(), Options);
            if (data != null && data.Version > 1)
                GD.PushWarning($"Save slot {slot + 1} was written by a newer version ({data.Version}).");
            return data;
        }
        catch (Exception e)
        {
            GD.PushError($"Save slot {slot + 1} is unreadable: {e.Message}");
            return null;
        }
    }

    /// <summary>The slot with the newest save (cursor default on the load screen).</summary>
    public static int LatestSlot()
    {
        int best = 0;
        ulong bestTime = 0;
        for (int i = 0; i < MaxSlots; i++)
        {
            if (!Exists(i)) continue;
            ulong t = FileAccess.GetModifiedTime(SlotPath(i));
            if (t > bestTime) { bestTime = t; best = i; }
        }
        return best;
    }

    public static string FormatPlaytime(long frames)
    {
        long s = frames / 60;
        return $"{s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}";
    }
}
