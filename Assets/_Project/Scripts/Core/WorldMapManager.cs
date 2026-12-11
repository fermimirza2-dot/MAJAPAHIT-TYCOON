using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class MapZoneData
{
    public string zoneId;
    public string zoneName;
    public int mapTier;
    public int recommendedCP;
    public MapHazard hazard;
    public Transform cameraAnchorPoint;
    [NonSerialized] public List<HeroAgent> assignedHeroes = new List<HeroAgent>();
    /// <summary>True when the last Expedition Ration could not be fully paid (squad fights at 85%).</summary>
    [NonSerialized] public bool isUnderSupplied;
    [NonSerialized] public int lastRationCost;
}

public class WorldMapManager : MonoBehaviour
{
    public const int MAX_HEROES_PER_ZONE = 4;
    public const float TICK_INTERVAL = 2.0f;

    public static WorldMapManager Instance;

    /// <summary>Raised when the camera teleports to a different zone.</summary>
    public event Action<MapZoneData> OnViewedZoneChanged;
    /// <summary>Raised whenever a hero is deployed to or recalled from a zone.</summary>
    public event Action<MapZoneData> OnZoneRosterChanged;
    /// <summary>Monsters slain in a zone this tick (hunts only; used by Royal Decrees).</summary>
    public event Action<MapZoneData, int> OnMonstersSlain;
    /// <summary>A T5+ squad just ran out of Expedition Rations (fires once per transition).</summary>
    public event Action<MapZoneData> OnZoneUnderSupplied;

    public List<MapZoneData> allZones = new List<MapZoneData>();
    public Camera mainIsometricCamera;
    [NonSerialized] public MapZoneData currentViewedZone;

    private float simulationTimer = 0f;

    void Awake()
    {
        Instance = this;
        // assignedHeroes is runtime-only; make sure every zone has a live list.
        for (int i = 0; i < allZones.Count; i++)
        {
            if (allZones[i].assignedHeroes == null) allZones[i].assignedHeroes = new List<HeroAgent>();
        }
    }

    void Start()
    {
        if (allZones.Count > 0) TeleportToZone(allZones[0].zoneId);
    }

    void Update()
    {
        simulationTimer += Time.deltaTime;
        if (simulationTimer >= TICK_INTERVAL)
        {
            simulationTimer -= TICK_INTERVAL;
            SimulateAllZonesBackground();
        }
    }

    // ------------------------------------------------------------------ Zone queries

    public MapZoneData GetZone(string zoneId)
    {
        if (string.IsNullOrEmpty(zoneId)) return null;
        for (int i = 0; i < allZones.Count; i++)
        {
            if (allZones[i].zoneId == zoneId) return allZones[i];
        }
        return null;
    }

    public MapZoneData FindZoneContainingHero(HeroAgent hero)
    {
        if (hero == null) return null;
        for (int i = 0; i < allZones.Count; i++)
        {
            if (allZones[i].assignedHeroes.Contains(hero)) return allZones[i];
        }
        return null;
    }

    public string FindFirstZoneWithFreeSlot()
    {
        for (int i = 0; i < allZones.Count; i++)
        {
            if (allZones[i].assignedHeroes.Count < MAX_HEROES_PER_ZONE) return allZones[i].zoneId;
        }
        return "";
    }

    // ------------------------------------------------------------------ Squad assignment

    public bool TryAssignHeroToZone(HeroAgent hero, string zoneId)
    {
        MapZoneData target = GetZone(zoneId);
        if (hero == null || target == null) return false;

        MapZoneData previous = FindZoneContainingHero(hero);
        if (previous == target) return true;
        if (target.assignedHeroes.Count >= MAX_HEROES_PER_ZONE) return false;

        if (previous != null)
        {
            previous.assignedHeroes.Remove(hero);
            OnZoneRosterChanged?.Invoke(previous);
        }

        target.assignedHeroes.Add(hero);
        OnZoneRosterChanged?.Invoke(target);
        return true;
    }

    public void UnassignHero(HeroAgent hero)
    {
        MapZoneData previous = FindZoneContainingHero(hero);
        if (previous == null) return;
        previous.assignedHeroes.Remove(hero);
        OnZoneRosterChanged?.Invoke(previous);
    }

    // ------------------------------------------------------------------ Camera

    public void TeleportToZone(string targetZoneId)
    {
        MapZoneData target = GetZone(targetZoneId);
        if (target == null) return;

        currentViewedZone = target;
        if (target.cameraAnchorPoint != null)
        {
            if (IsometricCameraController25D.Instance != null)
                IsometricCameraController25D.Instance.TeleportToAnchor(target.cameraAnchorPoint);
            else if (mainIsometricCamera != null)
                mainIsometricCamera.transform.position = target.cameraAnchorPoint.position;
        }

        OnViewedZoneChanged?.Invoke(target);
    }

    // ------------------------------------------------------------------ Balance formulas

    public static int GetGoldPerKill(int tier) => Mathf.RoundToInt(15f * Mathf.Pow(1.45f, tier - 1));
    public static int GetExpPerKill(int tier) => Mathf.RoundToInt(6f * Mathf.Pow(1.35f, tier - 1));
    public static float GetMissDamage(int tier) => 25f * Mathf.Pow(1.35f, tier - 1);

    public static int CountLivingHeroes(List<HeroAgent> squad)
    {
        int count = 0;
        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i] != null && !squad[i].IsKnockedOut) count++;
        }
        return count;
    }

    public static HeroAgent PickRandomLivingHero(List<HeroAgent> squad)
    {
        int living = CountLivingHeroes(squad);
        if (living == 0) return null;

        int pick = UnityEngine.Random.Range(0, living);
        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i] == null || squad[i].IsKnockedOut) continue;
            if (pick == 0) return squad[i];
            pick--;
        }
        return null;
    }

    public static HeroAgent FirstLivingHero(List<HeroAgent> squad)
    {
        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i] != null && !squad[i].IsKnockedOut) return squad[i];
        }
        return null;
    }

    // ------------------------------------------------------------------ Background simulation

    private void SimulateAllZonesBackground()
    {
        GuildEconomyManager economy = GuildEconomyManager.Instance;
        RegionBossManager bosses = RegionBossManager.Instance;
        if (economy == null) return;

        for (int z = 0; z < allZones.Count; z++)
        {
            MapZoneData zone = allZones[z];
            if (zone.assignedHeroes.Count == 0) continue;

            // Living Roots ticks everywhere, raids included.
            for (int i = 0; i < zone.assignedHeroes.Count; i++) zone.assignedHeroes[i].TickPassiveRegen(TICK_INTERVAL);

            if (bosses != null && bosses.IsBossActive(zone.zoneId)) continue; // squad is busy raiding

            HeroAgent hunter = PickRandomLivingHero(zone.assignedHeroes);
            if (hunter == null) continue;

            float synergyDropBonus, dmgReduction;
            int effectiveCP = SquadSynergyCalculator.CalculateEffectiveSquadCP(
                zone.assignedHeroes, zone.hazard, out synergyDropBonus, out dmgReduction);

            // Expedition Rations (T5+): unsupplied squads still fight, at reduced efficiency.
            if (!PayExpeditionRations(zone, economy))
                effectiveCP = Mathf.RoundToInt(effectiveCP * EconomyBalanceExtensions.UNSUPPLIED_EFFICIENCY);

            float powerRatio = (float)effectiveCP / Mathf.Max(1, zone.recommendedCP);
            float winChance = Mathf.Clamp(powerRatio * 0.75f, 0.05f, 0.98f);

            bool won = UnityEngine.Random.value <= winChance;
            if (!won)
            {
                // Swamp Venom: a monster that escaped may still succumb to the poison.
                HeroAgent venomHero;
                float venomChance = SquadSynergyCalculator.GetSquadVenomFinishChance(zone.assignedHeroes, out venomHero);
                if (venomHero != null && UnityEngine.Random.value < venomChance)
                {
                    won = true;
                    hunter = venomHero;
                    hunter.NotifyPassiveTriggered(EquipmentPassive.SwampVenom, hunter.GetAttackPower() * venomChance);
                }
            }

            if (won)
            {
                int kills = 1;

                // Ocean Gale: the hunter strikes twice and fells a second monster.
                if (hunter.Passives.twinStrikeChance > 0f && UnityEngine.Random.value < hunter.Passives.twinStrikeChance)
                {
                    kills++;
                    hunter.NotifyPassiveTriggered(EquipmentPassive.OceanGale, 2f);
                }

                // Smith's Oath / Pamor Radiance: every 4th attack bursts and clears one extra monster.
                for (int i = 0; i < zone.assignedHeroes.Count; i++)
                {
                    HeroAgent hero = zone.assignedHeroes[i];
                    if (hero.IsKnockedOut || !hero.RegisterAttackForBurst()) continue;
                    kills++;
                    hero.NotifyPassiveTriggered(hero.Passives.burstSource, hero.GetAttackPower() * hero.Passives.burstDamageMultiplier);
                }

                ResolveKills(zone, hunter, kills, effectiveCP, synergyDropBonus);
                hunter.ApplyLifesteal(hunter.GetAttackPower() * kills);
            }
            else
            {
                HeroAgent victim = PickRandomLivingHero(zone.assignedHeroes);
                if (victim != null) victim.TakeDamage(GetMissDamage(zone.mapTier) * (1f - dmgReduction));
            }
        }
    }

    /// <summary>Deducts this tick's rations. Returns false when the treasury could not cover them in full.</summary>
    public static bool PayExpeditionRations(MapZoneData zone, GuildEconomyManager economy)
    {
        int perHero = EconomyBalanceExtensions.GetRationPerHero(zone.mapTier);
        int cost = perHero * CountLivingHeroes(zone.assignedHeroes);
        zone.lastRationCost = cost;
        if (cost <= 0) { zone.isUnderSupplied = false; return true; }

        bool wasUnder = zone.isUnderSupplied;
        if (economy.guildTreasuryGold >= cost)
        {
            economy.guildTreasuryGold -= cost;
            zone.isUnderSupplied = false;
            return true;
        }

        economy.guildTreasuryGold = 0; // spend what is left, never go negative
        zone.isUnderSupplied = true;
        if (!wasUnder && Instance != null) Instance.OnZoneUnderSupplied?.Invoke(zone);
        return false;
    }

    private void ResolveKills(MapZoneData zone, HeroAgent hunter, int kills, int effectiveCP, float dropBonus)
    {
        OnMonstersSlain?.Invoke(zone, kills);
        GuildEconomyManager economy = GuildEconomyManager.Instance;
        float goldMult = hunter.GetTraitMultiplier(HeroTraitType.Greedy, 0.25f) * (1f + hunter.Passives.goldFindBonus);
        economy.AddHeroGoldAndTax(hunter, Mathf.RoundToInt(GetGoldPerKill(zone.mapTier) * kills * goldMult));
        economy.monsterMaterials += zone.mapTier * kills;

        int exp = GetExpPerKill(zone.mapTier) * kills;
        for (int i = 0; i < zone.assignedHeroes.Count; i++)
        {
            if (!zone.assignedHeroes[i].IsKnockedOut) zone.assignedHeroes[i].AddExperience(exp);
        }

        if (RegionBossManager.Instance != null) RegionBossManager.Instance.RegisterMonsterKill(zone.zoneId, kills);

        LootGenerator loot = LootGenerator.Instance;
        if (loot == null) return;
        for (int k = 0; k < kills; k++)
        {
            EquipmentItem drop = loot.TryGenerateDrop(zone.mapTier, zone.recommendedCP, effectiveCP, false, hunter, dropBonus);
            if (drop != null) economy.ProcessDroppedItem(hunter, drop);
        }
    }

    /// <summary>
    /// Expected kills per successful-or-venom tick multiplier used by offline rewards, mirroring the live simulation:
    /// venom converts misses, Ocean Gale adds twin kills (random hunter → squad average), bursts add 1 kill per 4 wins per holder.
    /// </summary>
    public static float GetExpectedKillsPerTick(List<HeroAgent> squad, float winChance)
    {
        int living = 0;
        float twinSum = 0f, burstRate = 0f;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent hero = squad[i];
            if (hero == null || hero.IsKnockedOut) continue;
            living++;
            HeroPassiveModifiers p = hero.Passives;
            twinSum += p.twinStrikeChance;
            if (p.burstEveryNthAttack > 0) burstRate += 1f / p.burstEveryNthAttack;
        }
        if (living == 0) return 0f;

        HeroAgent unused;
        float venom = SquadSynergyCalculator.GetSquadVenomFinishChance(squad, out unused);
        float successRate = winChance + (1f - winChance) * venom;
        return successRate * (1f + twinSum / living + burstRate);
    }
}
