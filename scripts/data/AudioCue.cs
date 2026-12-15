using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>A sound or music file with its volume and pitch (100 = normal), as the audio player plays it.</summary>
[GlobalClass]
public partial class AudioCue : Resource
{
    /// <summary>File name without extension, looked up in assets/audio/&lt;BGM|BGS|ME|SE&gt;.</summary>
    [Export] public string Name { get; set; } = "";
    [Export(PropertyHint.Range, "0,100")] public int Volume { get; set; } = 100;
    [Export(PropertyHint.Range, "50,150")] public int Pitch { get; set; } = 100;

    public JsonNode ToJson() => new JsonObject { ["name"] = Name, ["volume"] = Volume, ["pitch"] = Pitch };
}
