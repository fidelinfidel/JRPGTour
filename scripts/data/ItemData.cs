using Godot;

namespace JRPGTour;

/// <summary>Anything the party can carry: healing items, story items, gag items and equipment.</summary>
[GlobalClass]
public partial class ItemData : Resource
{
    public enum Kinds
    {
        /// <summary>Used up from the Items menu or in battle.</summary>
        Consumable,
        /// <summary>Story items: can't be used, sold or thrown away.</summary>
        Key,
        /// <summary>A famous item from a game on the tour. Sold on the extra shop shelf; does nothing.</summary>
        Gag,
        /// <summary>Worn by a party member, in their Special equipment slot.</summary>
        Equip,
    }

    [Export] public string Name { get; set; } = "";
    /// <summary>Shown in menus and shops. Player-facing text: written by Fidel.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    /// <summary>Index into the icon sheet (assets/graphics/System/IconSet); 0 = none.</summary>
    [Export] public int Icon { get; set; }
    /// <summary>Price in Bits; 0 = can't be bought.</summary>
    [Export] public int Price { get; set; }
    [Export] public Kinds Kind { get; set; } = Kinds.Consumable;

    [ExportGroup("Use")]
    /// <summary>Can be used from the Items menu (off for items that only work somewhere, like a Tent).</summary>
    [Export] public bool UsableInMenu { get; set; } = true;
    [Export] public int HealHp { get; set; }
    /// <summary>Actor id this item fully heals, whatever HealHp says (Coffee and Deformed); 0 = none.</summary>
    [Export] public int FullHealsActor { get; set; }
    [Export] public bool FullHeal { get; set; }
    [Export] public bool Revives { get; set; }
    [Export] public bool CuresPoison { get; set; }
    /// <summary>What it does beyond the fields above, for building it. Not shown in game.</summary>
    [Export(PropertyHint.MultilineText)] public string DesignNote { get; set; } = "";

    /// <summary>Whether using it from the Items menu could do anything (heals, revives or cures).</summary>
    public bool HasMenuEffect => Kind == Kinds.Consumable && UsableInMenu && (HealHp > 0 || FullHeal || Revives || FullHealsActor > 0);

    [ExportGroup("Equipment")]
    /// <summary>Which equipment slot it goes in.</summary>
    [Export] public EquipSlot Slot { get; set; } = EquipSlot.Special;
    /// <summary>Actor id of the party member it was made for; 0 = anyone can wear it.</summary>
    [Export] public int EquipFor { get; set; }
    /// <summary>Added to MaxHP, MaxMP, ATK, DEF, MAT, MDF, AGI, LUK while worn.</summary>
    [Export] public int[] StatBonus { get; set; } = new int[8];

    /// <summary>A battle skill the wearer has while it's on (Miza_Waltz's hats).</summary>
    [Export] public SkillData? GrantsSkill { get; set; }

    public int Bonus(Stat stat) => (int)stat < StatBonus.Length ? StatBonus[(int)stat] : 0;
    public bool CanEquip(int actorId, EquipSlot slot) => Kind == Kinds.Equip && Slot == slot && (EquipFor == 0 || EquipFor == actorId);

    [ExportGroup("Gag item")]
    /// <summary>The tour game it comes from.</summary>
    [Export] public string FromGame { get; set; } = "";
}
