using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Allocation-free synergy evaluation (shared scratch buffers, no LINQ). Knocked-out heroes
/// contribute neither CP, synergies nor gear passives. Main-thread only.
/// Gear passives read HeroAgent.Passives (cached per equipment change, never parsed per frame).
/// </summary>
public static class SquadSynergyCalculator
{
    public const float HAZARD_PENALTY_MULT = 0.70f;
    public const float MAX_DAMAGE_REDUCTION = 0.70f;
    public const float MAHAPATIH_SYNERGY_AMPLIFIER = 0.10f;
    public const float RESIST_SUBSTAT_THRESHOLD = HeroPassiveModifiers.RESIST_SUBSTAT_THRESHOLD;

    // Shared, read-only definitions. Do not mutate at runtime.
    public static readonly SquadSynergyBonus NusantaraExpedition = new SquadSynergyBonus
    {
        synergyName = "Nusantara Expedition",
        description = "4 different Jobs: +25% Squad CP, +15% Rare Drop Rate & -15% Damage Taken.",
        cpMultiplier = 1.25f, damageReduction = 0.15f, bonusDropRate = 0.15f
    };

    public static readonly SquadSynergyBonus MajapahitVanguard = new SquadSynergyBonus
    {
        synergyName = "Majapahit Vanguard",
        description = "Pierces Heavy Armor: +30% Squad CP & -20% Damage Taken.",
        cpMultiplier = 1.30f, damageReduction = 0.20f, counteredHazard = MapHazard.HeavyArmor
    };

    public static readonly SquadSynergyBonus JavaSanctifiers = new SquadSynergyBonus
    {
        synergyName = "Java Sanctifiers",
        description = "Full immunity to Poison Swamp & Undead Curse, +20% Squad CP.",
        cpMultiplier = 1.20f, counteredHazard = MapHazard.PoisonSwamp, secondaryCounteredHazard = MapHazard.UndeadCurse
    };

    public static readonly SquadSynergyBonus TrowulanTreasureHunters = new SquadSynergyBonus
    {
        synergyName = "Trowulan Treasure Hunters",
        description = "+25% Rare Equipment Drop Rate & +18% Squad CP.",
        cpMultiplier = 1.18f, bonusDropRate = 0.25f
    };

    public static readonly SquadSynergyBonus VolcanoJungleWardens = new SquadSynergyBonus
    {
        synergyName = "Volcano & Jungle Wardens",
        description = "Immune to Magma Burn, +20% Squad CP & -15% Damage Taken.",
        cpMultiplier = 1.20f, damageReduction = 0.15f, counteredHazard = MapHazard.MagmaBurn
    };

    public static readonly SquadSynergyBonus MahapatihCommand = new SquadSynergyBonus
    {
        synergyName = "Mahapatih Command",
        description = "+25% Global Squad CP, +10% Drop Bonus & amplifies all other Synergies by 10%.",
        cpMultiplier = 1.25f, bonusDropRate = 0.10f
    };

    private static readonly bool[] jobPresence = new bool[Enum.GetValues(typeof(HeroJob)).Length];
    private static readonly List<SquadSynergyBonus> scratchSynergies = new List<SquadSynergyBonus>(8);

    private static bool Has(HeroJob job) => jobPresence[(int)job];

    /// <summary>Allocating convenience overload for UI previews.</summary>
    public static List<SquadSynergyBonus> EvaluateSquadSynergies(List<HeroAgent> squad)
    {
        List<SquadSynergyBonus> result = new List<SquadSynergyBonus>();
        EvaluateSquadSynergies(squad, result);
        return result;
    }

    public static void EvaluateSquadSynergies(List<HeroAgent> squad, List<SquadSynergyBonus> results)
    {
        results.Clear();
        if (squad == null || squad.Count == 0) return;

        Array.Clear(jobPresence, 0, jobPresence.Length);
        int distinctJobs = 0;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            int idx = (int)hero.job;
            if (!jobPresence[idx]) { jobPresence[idx] = true; distinctJobs++; }
        }

        if (distinctJobs >= 4) results.Add(NusantaraExpedition);
        if (Has(HeroJob.Bhayangkara) && Has(HeroJob.EmpuKeris) && (Has(HeroJob.Pemanah) || Has(HeroJob.Senopati))) results.Add(MajapahitVanguard);
        if (Has(HeroJob.Tabib) && (Has(HeroJob.Brahmana) || Has(HeroJob.Resi))) results.Add(JavaSanctifiers);
        if (Has(HeroJob.TelikSandi) && (Has(HeroJob.PendekarSilat) || Has(HeroJob.Pemanah))) results.Add(TrowulanTreasureHunters);
        if (Has(HeroJob.Pawang) && (Has(HeroJob.Bhayangkara) || Has(HeroJob.Tabib))) results.Add(VolcanoJungleWardens);
        if (Has(HeroJob.Senopati)) results.Add(MahapatihCommand);
    }

    public static int CalculateEffectiveSquadCP(List<HeroAgent> squad, MapHazard zoneHazard, out float totalDropBonus, out float totalDamageReduction)
    {
        totalDropBonus = 0f;
        totalDamageReduction = 0f;
        if (squad == null || squad.Count == 0) return 0;

        float rawCP = 0f;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero != null && !hero.IsKnockedOut) rawCP += hero.CalculateCombatPower();
        }
        if (rawCP <= 0f) return 0;

        EvaluateSquadSynergies(squad, scratchSynergies);

        float otherCpBonus = 0f, otherDrop = 0f, otherReduction = 0f;
        float commandCpBonus = 0f, commandDrop = 0f;
        bool hazardCountered = zoneHazard == MapHazard.None;

        for (int i = 0; i < scratchSynergies.Count; i++)
        {
            SquadSynergyBonus syn = scratchSynergies[i];
            if (syn == MahapatihCommand)
            {
                commandCpBonus += syn.cpMultiplier - 1f;
                commandDrop += syn.bonusDropRate;
            }
            else
            {
                otherCpBonus += syn.cpMultiplier - 1f;
                otherDrop += syn.bonusDropRate;
                otherReduction += syn.damageReduction;
            }
            if (!hazardCountered && syn.Counters(zoneHazard)) hazardCountered = true;
        }

        if (commandCpBonus > 0f)
        {
            float amp = 1f + MAHAPATIH_SYNERGY_AMPLIFIER;
            otherCpBonus *= amp;
            otherDrop *= amp;
            otherReduction *= amp;
        }

        // Gear passives: Nusantara Bastion (strongest source), Wilwatikta Radiance (additive drop rate).
        float gearReduction, gearDrop;
        GetGearSquadBonuses(squad, out gearReduction, out gearDrop);

        totalDropBonus = otherDrop + commandDrop + gearDrop;
        totalDamageReduction = Mathf.Clamp(otherReduction + gearReduction, 0f, MAX_DAMAGE_REDUCTION);

        if (!hazardCountered) hazardCountered = HasMatchingEquipResist(squad, zoneHazard);
        float hazardPenalty = hazardCountered ? 1f : HAZARD_PENALTY_MULT;

        // Nusantara Vanguard (Sumpah Palapa) is a permanent, separate multiplier.
        return Mathf.RoundToInt(rawCP * (1f + otherCpBonus + commandCpBonus) * hazardPenalty * SumpahPalapaPrestigeManager.SquadCPMultiplier);
    }

    private static void GetGearSquadBonuses(List<HeroAgent> squad, out float damageReduction, out float dropBonus)
    {
        damageReduction = 0f;
        dropBonus = 0f;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            HeroPassiveModifiers p = hero.Passives;
            if (p.squadDamageReduction > damageReduction) damageReduction = p.squadDamageReduction;
            dropBonus += p.dropRateBonus;
        }
    }

    /// <summary>Strongest Crag Breaker armor penetration among living heroes.</summary>
    public static float GetSquadArmorPenetration(List<HeroAgent> squad)
    {
        float best = 0f;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            float pen = hero.Passives.armorPenetration;
            if (pen > best) best = pen;
        }
        return best;
    }

    /// <summary>Chance that Swamp Venom still finishes a monster the squad failed to kill (strongest venom wins).</summary>
    public static float GetSquadVenomFinishChance(List<HeroAgent> squad, out HeroAgent venomHero)
    {
        float best = 0f;
        venomHero = null;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            float venom = hero.Passives.venomDamageOfAttack;
            if (venom > best) { best = venom; venomHero = hero; }
        }
        return best;
    }

    /// <summary>Sub-stat that counters a hazard through gear, or null if only a Synergy can counter it.</summary>
    public static string GetHazardCounterStat(MapHazard hazard)
    {
        switch (hazard)
        {
            case MapHazard.PoisonSwamp: return SubStatNames.PoisonResist;
            case MapHazard.MagmaBurn: return SubStatNames.FireResist;
            case MapHazard.HeavyArmor: return SubStatNames.ArmorPen;
            default: return null;
        }
    }

    /// <summary>Gear counters: resist sub-stats (10+) and immunity passives, read from each hero's cached modifiers.</summary>
    private static bool HasMatchingEquipResist(List<HeroAgent> squad, MapHazard hazard)
    {
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            if (hero.Passives.Counters(hazard)) return true;
        }
        return false;
    }
}
