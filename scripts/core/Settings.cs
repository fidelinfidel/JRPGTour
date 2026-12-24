using Godot;

namespace JRPGTour;

/// <summary>Player options that belong to the computer, not the save file (user://settings.cfg). Controls keep their own file.</summary>
public static class Settings
{
    /// <summary>Tests point this somewhere else.</summary>
    internal static string FilePath = "user://settings.cfg";

    static bool? _streamSafe;

    /// <summary>On (the default, and whenever the file is missing or damaged): battles only play stock music and tracks
    /// marked as cleared for streaming. Off: the real games' tracks play too.</summary>
    public static bool StreamSafeMusic
    {
        get => _streamSafe ??= Read();
        set
        {
            _streamSafe = value;
            var file = new ConfigFile();
            file.Load(FilePath); // keep whatever else is in there
            file.SetValue("music", "stream_safe", value);
            var error = file.Save(FilePath);
            if (error != Error.Ok) GD.PushError($"Couldn't save the options to {FilePath}: {error}");
        }
    }

    static bool Read()
    {
        var file = new ConfigFile();
        if (file.Load(FilePath) != Error.Ok) return true;
        return file.GetValue("music", "stream_safe", true) is not { VariantType: Variant.Type.Bool } v || v.AsBool();
    }

    /// <summary>For tests: reads the file again, as after a restart.</summary>
    internal static void Reload() => _streamSafe = null;
}
