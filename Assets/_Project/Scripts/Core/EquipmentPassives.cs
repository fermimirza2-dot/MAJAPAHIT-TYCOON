using System;

/// <summary>Every equipment passive in the game. Stored on EquipmentItem / EquipmentBlueprint (serialized as int).</summary>
public enum EquipmentPassive
{
    None = 0,
    LivingRoots = 1,        // T1 Ironwood Buckler
    SwampVenom = 2,         // T2 Dragonfang Kris
    CragBreaker = 3,        // T3 Rujakpolo Mace
    VolcanicHeart = 4,      // T4 Magma Pearl Amulet
    SacredWard = 5,         // T5 Purwo Mantra Robe
    OceanGale = 6,          // T6 Pasopati Greatbow
    NusantaraBastion = 7,   // T7 Majapahit Royal Plate
    SmithsOath = 8,         // T8 Kris of Mpu Gandring
    TidalBlessing = 9,      // T9 Signet of the South Sea
    WilwatiktaRadiance = 10,// T10 Crown of Surya Majapahit
    PamorRadiance = 11,     // Legendary monster drop
    GrandPamor = 12         // Legendary Besalen forge result
}

/// <summary>Numeric effect values of one passive. All percentages are fractions (0.20 = 20%).</summary>
public struct PassiveDefinition
{
    public EquipmentPassive id;
    public string displayName;
    public string description;

    public float allStatsBonus;          // CP and Max HP
    public float fireDamageBonus;        // CP
    public float attackSpeedBonus;       // skill cooldown speed
    public float twinStrikeChance;       // extra kill (hunts) / double skill hit (bosses)
    public float critDamageBonus;
    public float lifesteal;              // fraction of damage dealt healed back
    public float hpRegenPerSecond;       // fraction of Max HP per second
    public float venomDamageOfAttack;    // DoT per attack as fraction of attack power
    public float armorPenetration;       // ignores this fraction of boss Defense
    public float healingBonus;           // outgoing heals
    public float squadDamageReduction;   // squad-wide, strongest source wins
    public float dropRateBonus;          // squad-wide, additive
    public int burstEveryNthAttack;      // 0 = none
    public float burstDamageMultiplier;  // of attack power, AoE
    public MapHazard immunity;
}

/// <summary>Single source of truth for passive names, descriptions and numbers.</summary>
public static class PassiveLibrary
{
    private static readonly PassiveDefinition[] Definitions = BuildDefinitions();

    private static PassiveDefinition[] BuildDefinitions()
    {
        PassiveDefinition[] d = new PassiveDefinition[Enum.GetValues(typeof(EquipmentPassive)).Length];
        d[0] = new PassiveDefinition { id = EquipmentPassive.None, displayName = "", description = "" };

        d[1] = new PassiveDefinition { id = EquipmentPassive.LivingRoots, displayName = "Living Roots",
            description = "Restores 2% Max HP every 3 seconds.", hpRegenPerSecond = 0.02f / 3f };
        d[2] = new PassiveDefinition { id = EquipmentPassive.SwampVenom, displayName = "Swamp Venom",
            description = "Attacks poison the target for 15% ATK. Escaping monsters may still succumb to the venom.", venomDamageOfAttack = 0.15f };
        d[3] = new PassiveDefinition { id = EquipmentPassive.CragBreaker, displayName = "Crag Breaker",
            description = "Ignores 35% of enemy Defense and counters Heavy Armor.", armorPenetration = 0.35f, immunity = MapHazard.HeavyArmor };
        d[4] = new PassiveDefinition { id = EquipmentPassive.VolcanicHeart, displayName = "Volcanic Heart",
            description = "Immune to Magma Burn & +18% Fire Damage.", fireDamageBonus = 0.18f, immunity = MapHazard.MagmaBurn };
        d[5] = new PassiveDefinition { id = EquipmentPassive.SacredWard, displayName = "Sacred Ward",
            description = "Immune to Undead Curse & +25% healing done.", healingBonus = 0.25f, immunity = MapHazard.UndeadCurse };
        d[6] = new PassiveDefinition { id = EquipmentPassive.OceanGale, displayName = "Ocean Gale",
            description = "+20% Attack Speed & 25% chance to strike twice.", attackSpeedBonus = 0.20f, twinStrikeChance = 0.25f };
        d[7] = new PassiveDefinition { id = EquipmentPassive.NusantaraBastion, displayName = "Nusantara Bastion",
            description = "Reduces squad damage taken by 20%.", squadDamageReduction = 0.20f };
        d[8] = new PassiveDefinition { id = EquipmentPassive.SmithsOath, displayName = "Smith's Oath",
            description = "Every 4th attack triggers a 150% AoE fire burst.", burstEveryNthAttack = 4, burstDamageMultiplier = 1.5f };
        d[9] = new PassiveDefinition { id = EquipmentPassive.TidalBlessing, displayName = "Tidal Blessing",
            description = "+25% Crit Damage & +15% Lifesteal.", critDamageBonus = 0.25f, lifesteal = 0.15f };
        d[10] = new PassiveDefinition { id = EquipmentPassive.WilwatiktaRadiance, displayName = "Wilwatikta Radiance",
            description = "+20% All Stats & +25% squad Drop Rate.", allStatsBonus = 0.20f, dropRateBonus = 0.25f };
        d[11] = new PassiveDefinition { id = EquipmentPassive.PamorRadiance, displayName = "Pamor Radiance",
            description = "Every 4th attack triggers a 150% AoE fire burst.", burstEveryNthAttack = 4, burstDamageMultiplier = 1.5f };
        d[12] = new PassiveDefinition { id = EquipmentPassive.GrandPamor, displayName = "Grand Pamor",
            description = "+20% All Combat Stats & +15% Attack Speed.", allStatsBonus = 0.20f, attackSpeedBonus = 0.15f };
        return d;
    }

    public static PassiveDefinition Get(EquipmentPassive id)
    {
        int idx = (int)id;
        return idx >= 0 && idx < Definitions.Length ? Definitions[idx] : Definitions[0];
    }

    public static string GetDisplayName(EquipmentPassive id) => Get(id).displayName;

    /// <summary>"Name: Description" text stored in EquipmentItem.uniquePassive for the UI.</summary>
    public static string GetDisplayText(EquipmentPassive id)
    {
        if (id == EquipmentPassive.None) return null;
        PassiveDefinition def = Get(id);
        return def.displayName + ": " + def.description;
    }

    // English names used by the previous build's save files, mapped once at load time (never per frame).
    private static readonly string[] LegacyNames =
    {
        "Liferoot",
        "Marsh Venom",
        "Reefbreaker",
        "Lava Heart",
        "Warding Rajah",
        "Ocean Gale",
        "Bulwark of Nusantara",
        "Empu's Oath",
        "Blessing of the Southern Sea",
        "Radiance of Wilwatikta",
        "Pamor Radiance",
        "Grand Pamor"
    };
    private static readonly EquipmentPassive[] LegacyTargets =
    {
        EquipmentPassive.LivingRoots,
        EquipmentPassive.SwampVenom,
        EquipmentPassive.CragBreaker,
        EquipmentPassive.VolcanicHeart,
        EquipmentPassive.SacredWard,
        EquipmentPassive.OceanGale,
        EquipmentPassive.NusantaraBastion,
        EquipmentPassive.SmithsOath,
        EquipmentPassive.TidalBlessing,
        EquipmentPassive.WilwatiktaRadiance,
        EquipmentPassive.PamorRadiance,
        EquipmentPassive.GrandPamor
    };

    /// <summary>Resolves a passive from its display text ("Name: ..."). Load-time migration only.</summary>
    public static EquipmentPassive ResolveFromText(string text)
    {
        if (string.IsNullOrEmpty(text)) return EquipmentPassive.None;
        for (int i = 1; i < Definitions.Length; i++)
        {
            if (text.StartsWith(Definitions[i].displayName, StringComparison.OrdinalIgnoreCase)) return Definitions[i].id;
        }
        for (int i = 0; i < LegacyNames.Length; i++)
        {
            if (text.StartsWith(LegacyNames[i], StringComparison.OrdinalIgnoreCase)) return LegacyTargets[i];
        }
        return EquipmentPassive.None;
    }

    /// <summary>Upgrades a pre-enum item in place (sets the enum and refreshes its English display text).</summary>
    public static void MigrateItem(EquipmentItem item)
    {
        if (item == null) return;
        if (item.passive == EquipmentPassive.None) item.passive = ResolveFromText(item.uniquePassive);
        if (item.passive != EquipmentPassive.None) item.uniquePassive = GetDisplayText(item.passive);
    }
}

/// <summary>
/// Aggregated, cached combat modifiers of one hero (passives + sub-stats of equipped gear).
/// Rebuilt by HeroAgent only when its equipped items change.
/// </summary>
public class HeroPassiveModifiers
{
    public const float RESIST_SUBSTAT_THRESHOLD = 10f;
    public const float MAX_CRIT_CHANCE = 0.75f;
    public const float MAX_LIFESTEAL = 0.50f;

    public float combatPowerMultiplier = 1f;
    public float maxHpMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;
    public float twinStrikeChance;
    public float critChance;
    public float critDamageBonus;
    public float lifesteal;
    public float hpRegenPerSecond;
    public float venomDamageOfAttack;
    public float armorPenetration;
    public float healingMultiplier = 1f;
    public float squadDamageReduction;
    public float dropRateBonus;
    public float goldFindBonus;
    public int burstEveryNthAttack;
    public float burstDamageMultiplier;
    public EquipmentPassive burstSource;

    public bool countersPoison, countersMagma, countersHeavyArmor, countersUndead;

    public void Reset()
    {
        combatPowerMultiplier = maxHpMultiplier = attackSpeedMultiplier = healingMultiplier = 1f;
        twinStrikeChance = critChance = critDamageBonus = lifesteal = hpRegenPerSecond = 0f;
        venomDamageOfAttack = armorPenetration = squadDamageReduction = dropRateBonus = goldFindBonus = 0f;
        burstEveryNthAttack = 0;
        burstDamageMultiplier = 0f;
        burstSource = EquipmentPassive.None;
        countersPoison = countersMagma = countersHeavyArmor = countersUndead = false;
    }

    public bool Counters(MapHazard hazard)
    {
        switch (hazard)
        {
            case MapHazard.PoisonSwamp: return countersPoison;
            case MapHazard.MagmaBurn: return countersMagma;
            case MapHazard.HeavyArmor: return countersHeavyArmor;
            case MapHazard.UndeadCurse: return countersUndead;
            default: return true;
        }
    }

    public void AddItem(EquipmentItem item)
    {
        if (item == null) return;
        AddPassive(item.passive);

        if (item.subStats == null) return;
        for (int i = 0; i < item.subStats.Count; i++)
        {
            SubStat s = item.subStats[i];
            switch (s.statName)
            {
                case SubStatNames.CritRate: critChance += s.value / 100f; break;
                case SubStatNames.CritDamage: critDamageBonus += s.value / 100f; break;
                case SubStatNames.Lifesteal: lifesteal += s.value / 100f; break;
                case SubStatNames.GoldFind: goldFindBonus += s.value / 100f; break;
                case SubStatNames.PoisonResist: if (s.value >= RESIST_SUBSTAT_THRESHOLD) countersPoison = true; break;
                case SubStatNames.FireResist: if (s.value >= RESIST_SUBSTAT_THRESHOLD) countersMagma = true; break;
                case SubStatNames.ArmorPen: if (s.value >= RESIST_SUBSTAT_THRESHOLD) countersHeavyArmor = true; break;
            }
        }
    }

    private void AddPassive(EquipmentPassive id)
    {
        if (id == EquipmentPassive.None) return;
        PassiveDefinition d = PassiveLibrary.Get(id);

        combatPowerMultiplier += d.allStatsBonus + d.fireDamageBonus;
        maxHpMultiplier += d.allStatsBonus;
        attackSpeedMultiplier += d.attackSpeedBonus;
        twinStrikeChance += d.twinStrikeChance;
        critDamageBonus += d.critDamageBonus;
        lifesteal += d.lifesteal;
        hpRegenPerSecond += d.hpRegenPerSecond;
        venomDamageOfAttack += d.venomDamageOfAttack;
        armorPenetration = Math.Max(armorPenetration, d.armorPenetration);
        healingMultiplier += d.healingBonus;
        squadDamageReduction = Math.Max(squadDamageReduction, d.squadDamageReduction);
        dropRateBonus += d.dropRateBonus;

        if (d.burstEveryNthAttack > 0 && d.burstDamageMultiplier > burstDamageMultiplier)
        {
            burstEveryNthAttack = d.burstEveryNthAttack;
            burstDamageMultiplier = d.burstDamageMultiplier;
            burstSource = id;
        }

        switch (d.immunity)
        {
            case MapHazard.PoisonSwamp: countersPoison = true; break;
            case MapHazard.MagmaBurn: countersMagma = true; break;
            case MapHazard.HeavyArmor: countersHeavyArmor = true; break;
            case MapHazard.UndeadCurse: countersUndead = true; break;
        }
    }

    public void ClampTotals()
    {
        if (critChance > MAX_CRIT_CHANCE) critChance = MAX_CRIT_CHANCE;
        if (lifesteal > MAX_LIFESTEAL) lifesteal = MAX_LIFESTEAL;
        if (twinStrikeChance > 1f) twinStrikeChance = 1f;
    }
}
