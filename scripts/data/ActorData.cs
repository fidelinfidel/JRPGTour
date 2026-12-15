using System;
using Godot;

namespace JRPGTour;

/// <summary>A party member. Stats grow in a straight line from level 1 to the max level.</summary>
[GlobalClass]
public partial class ActorData : Resource
{
    /// <summary>Number used by \N[n] in messages and by saves. Never reuse one.</summary>
    [Export] public int Id { get; set; }
    [Export] public string Name { get; set; } = "";
    [Export] public string Nickname { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    [ExportGroup("Graphics")]
    /// <summary>Walking sprite sheet in assets/graphics/Characters, and which of its 8 characters.</summary>
    [Export] public string CharacterName { get; set; } = "";
    [Export] public int CharacterIndex { get; set; }
    /// <summary>Face sheet in assets/graphics/Faces, and which of its 8 faces.</summary>
    [Export] public string FaceName { get; set; } = "";
    [Export] public int FaceIndex { get; set; }

    [ExportGroup("Growth")]
    [Export] public int InitialLevel { get; set; } = 1;
    [Export] public int MaxLevel { get; set; } = 30;
    /// <summary>MaxHP, MaxMP, ATK, DEF, MAT, MDF, AGI, LUK at level 1.</summary>
    [Export] public int[] StatsAtLevel1 { get; set; } = { 100, 10, 10, 10, 10, 10, 10, 10 };
    /// <summary>The same eight stats at the max level.</summary>
    [Export] public int[] StatsAtMaxLevel { get; set; } = { 100, 10, 10, 10, 10, 10, 10, 10 };

    [ExportGroup("Battle")]
    [Export] public Godot.Collections.Array<SkillData> Skills { get; set; } = new();

    public int StatAt(Stat stat, int level)
    {
        int i = (int)stat, a = StatsAtLevel1[i], b = StatsAtMaxLevel[i];
        if (MaxLevel <= 1) return a;
        float t = Math.Clamp((level - 1) / (float)(MaxLevel - 1), 0, 1);
        return (int)MathF.Round(a + (b - a) * t);
    }
}
