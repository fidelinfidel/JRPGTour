namespace JRPGTour;

/// <summary>The eight battle stats, in the order every stat array uses.</summary>
public enum Stat { MaxHp, MaxMp, Atk, Def, Mat, Mdf, Agi, Luk }

/// <summary>Equipment slots, in the order the Equip screen lists them. Special holds each member's hidden item.</summary>
public enum EquipSlot { Weapon, Shield, Head, Body, Special }

public static class StatNames
{
    public static readonly string[] Short = { "Max HP", "Max MP", "ATK", "DEF", "MAT", "MDF", "AGI", "LUK" };
    public static readonly string[] Slots = { "Weapon", "Shield", "Head", "Body", "Special" };
}
