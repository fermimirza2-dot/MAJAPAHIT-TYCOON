using System;
using System.Collections.Generic;

public enum HeroJob
{
    Bhayangkara,    // 1. Vanguard / Tank
    Pemanah,        // 2. Ranger / Crit DPS
    Brahmana,       // 3. Mystic / Magic AoE
    Tabib,          // 4. Healer / Purifier
    PendekarSilat,  // 5. Evasion Bruiser
    TelikSandi,     // 6. Shadow Assassin / Gobog bonus
    EmpuKeris,      // 7. Weapon Buffer / Armor Break
    Pawang,         // 8. Beast Tamer
    Resi,           // 9. Hermit Warlock / Boss Slayer
    Senopati        // 10. Grand Warlord / Team Aura
}

public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary }
public enum EquipSlot { Weapon, Armor, Accessory }
public enum MapHazard { None, PoisonSwamp, MagmaBurn, HeavyArmor, UndeadCurse }

/// <summary>Canonical sub-stat identifiers shared by loot, forging and hazard checks.</summary>
public static class SubStatNames
{
    public const string CritRate = "CritRate";
    public const string CritDamage = "CritDamage";
    public const string Lifesteal = "Lifesteal";
    public const string PoisonResist = "PoisonResist";
    public const string FireResist = "FireResist";
    public const string ArmorPen = "ArmorPen";
    public const string GoldFind = "GoldFind";

    public static readonly string[] Pool = { CritRate, CritDamage, Lifesteal, PoisonResist, FireResist, ArmorPen, GoldFind };
}

[Serializable]
public class SubStat
{
    public string statName;
    public float value;
}

[Serializable]
public class EquipmentItem
{
    public const int MAX_UPGRADE_LEVEL = 15;

    public string itemId;
    public string itemName;
    public EquipSlot slot;
    public ItemRarity rarity;
    public int tier;
    public int upgradeLevel; // +0 to +15
    /// <summary>Times this item was reforged at Besalen (raises the next reforge cost).</summary>
    public int rerollCount;
    /// <summary>Runtime change counter; bumped whenever sub-stats change so HeroAgent rebuilds its passive cache.</summary>
    [NonSerialized] public int statVersion;
    public float baseMainStat;
    public List<SubStat> subStats = new List<SubStat>();
    public EquipmentPassive passive = EquipmentPassive.None;
    /// <summary>Display text only ("Name: Description"). Combat logic reads <see cref="passive"/>.</summary>
    public string uniquePassive;

    public float GetTotalPower()
    {
        float rarityMult = 1f + ((int)rarity * 0.25f);
        float upgradeMult = 1f + (upgradeLevel * 0.12f);
        return baseMainStat * rarityMult * upgradeMult;
    }

    public bool HasSubStat(string statName, float minValue)
    {
        if (subStats == null) return false;
        for (int i = 0; i < subStats.Count; i++)
        {
            if (subStats[i].statName == statName && subStats[i].value >= minValue) return true;
        }
        return false;
    }
}
