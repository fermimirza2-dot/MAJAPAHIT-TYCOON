using UnityEngine;
using System;
using System.Collections.Generic;

public class RegionBossManager : MonoBehaviour
{
    public const float BOSS_TICK_RATE = 1.5f;
    public const float ENRAGE_HP_THRESHOLD = 0.35f;
    public const float BOSS_SLAYER_BONUS = 0.25f;
    /// <summary>Region Bosses mitigate this share of incoming damage. Crag Breaker ignores part of it.</summary>
    public const float BOSS_DEFENSE = 0.20f;
    public const float SQUAD_BASE_DAMAGE_FACTOR = 0.35f;

    public static RegionBossManager Instance;

    public event Action<RegionBossData> OnBossProgressUpdated;
    public event Action<RegionBossData> OnBossSpawned;
    public event Action<RegionBossData, float, bool> OnBossDamaged;
    public event Action<RegionBossData, EquipmentBlueprint> OnBossDefeated;
    public event Action<RegionBossData> OnBossRaidFailed;

    public List<RegionBossData> regionBosses = new List<RegionBossData>();
    public List<EquipmentBlueprint> unlockedBlueprints = new List<EquipmentBlueprint>();

    private float bossCombatTimer = 0f;

    void Awake() => Instance = this;

    void Update()
    {
        bossCombatTimer += Time.deltaTime;
        if (bossCombatTimer >= BOSS_TICK_RATE)
        {
            bossCombatTimer -= BOSS_TICK_RATE;
            ProcessActiveBossFights();
        }
    }

    public RegionBossData GetBossForZone(string zoneId)
    {
        for (int i = 0; i < regionBosses.Count; i++)
        {
            if (regionBosses[i].targetZoneId == zoneId) return regionBosses[i];
        }
        return null;
    }

    public bool IsBossActive(string zoneId)
    {
        RegionBossData boss = GetBossForZone(zoneId);
        return boss != null && boss.isBossSpawned;
    }

    public void RegisterMonsterKill(string zoneId, int killCount = 1)
    {
        RegionBossData boss = GetBossForZone(zoneId);
        if (boss == null || boss.isBossSpawned) return;

        boss.currentZoneKills = Mathf.Min(boss.killsRequiredToSummon, boss.currentZoneKills + killCount);
        OnBossProgressUpdated?.Invoke(boss);

        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (iap != null && iap.entitlements.hasAutoBossSummon && CanSummonBoss(zoneId)) SummonRegionBoss(zoneId);
    }

    public bool CanSummonBoss(string zoneId)
    {
        RegionBossData boss = GetBossForZone(zoneId);
        if (boss == null || boss.isBossSpawned || boss.currentZoneKills < boss.killsRequiredToSummon) return false;

        MapZoneData zone = WorldMapManager.Instance != null ? WorldMapManager.Instance.GetZone(zoneId) : null;
        return zone != null && WorldMapManager.CountLivingHeroes(zone.assignedHeroes) > 0;
    }

    public bool SummonRegionBoss(string zoneId)
    {
        if (!CanSummonBoss(zoneId)) return false;
        RegionBossData boss = GetBossForZone(zoneId);

        boss.currentZoneKills = 0;
        boss.currentHP = boss.maxHP;
        boss.isBossSpawned = true;
        boss.isEnraged = false;

        OnBossSpawned?.Invoke(boss);
        return true;
    }

    private void ProcessActiveBossFights()
    {
        WorldMapManager world = WorldMapManager.Instance;
        if (world == null) return;

        for (int b = 0; b < regionBosses.Count; b++)
        {
            RegionBossData boss = regionBosses[b];
            if (!boss.isBossSpawned) continue;

            MapZoneData zone = world.GetZone(boss.targetZoneId);
            if (zone == null || WorldMapManager.CountLivingHeroes(zone.assignedHeroes) == 0)
            {
                EndRaidAsFailure(boss, zone);
                continue;
            }

            float dropBonus, dmgReduction;
            int effectiveCP = SquadSynergyCalculator.CalculateEffectiveSquadCP(zone.assignedHeroes, zone.hazard, out dropBonus, out dmgReduction);

            int bossSlayers = 0;
            float heroDamage = 0f;
            for (int i = 0; i < zone.assignedHeroes.Count; i++)
            {
                HeroAgent hero = zone.assignedHeroes[i];
                if (hero.IsKnockedOut) continue;
                if (hero.HasTrait(HeroTraitType.BossSlayer)) bossSlayers++;

                float dealt = 0f;
                JobSkillController skillCtrl = hero.GetComponent<JobSkillController>();
                if (skillCtrl != null) dealt += skillCtrl.TickSkillCombat(BOSS_TICK_RATE, zone.assignedHeroes);

                HeroPassiveModifiers passives = hero.Passives;
                float attackPower = hero.GetAttackPower();

                // Swamp Venom: poison ticks on every boss round.
                if (passives.venomDamageOfAttack > 0f) dealt += attackPower * passives.venomDamageOfAttack;

                // Smith's Oath / Pamor Radiance: every 4th round erupts for 150% AoE.
                if (hero.RegisterAttackForBurst())
                {
                    float burst = attackPower * passives.burstDamageMultiplier;
                    dealt += burst;
                    hero.NotifyPassiveTriggered(passives.burstSource, burst);
                }

                heroDamage += dealt;
                // Tidal Blessing / Lifesteal gear: heal from the hero's own share of the damage.
                hero.ApplyLifesteal(attackPower + dealt);
            }

            // Crag Breaker lowers boss Defense. Normalised so a squad with no penetration deals exactly the pre-Defense baseline.
            float armorPen = SquadSynergyCalculator.GetSquadArmorPenetration(zone.assignedHeroes);
            float defenseFactor = (1f - BOSS_DEFENSE * (1f - armorPen)) / (1f - BOSS_DEFENSE);

            float totalSquadDamage = (effectiveCP * SQUAD_BASE_DAMAGE_FACTOR + heroDamage)
                                     * (1f + bossSlayers * BOSS_SLAYER_BONUS) * defenseFactor;
            boss.currentHP -= totalSquadDamage;

            if (!boss.isEnraged && boss.currentHP > 0 && boss.currentHP <= boss.maxHP * ENRAGE_HP_THRESHOLD)
                boss.isEnraged = true;

            OnBossDamaged?.Invoke(boss, totalSquadDamage, boss.isEnraged);

            if (boss.currentHP <= 0)
            {
                HandleBossVictory(boss, zone, effectiveCP, dropBonus);
                continue;
            }

            float bossDmg = boss.baseAttack * (boss.isEnraged ? 1.5f : 1.0f) * (1f - dmgReduction);
            DistributeBossDamageToSquad(zone.assignedHeroes, bossDmg, boss.isEnraged);

            if (WorldMapManager.CountLivingHeroes(zone.assignedHeroes) == 0) EndRaidAsFailure(boss, zone);
        }
    }

    private static void DistributeBossDamageToSquad(List<HeroAgent> squad, float totalBossDmg, bool isAoEPhase)
    {
        if (isAoEPhase)
        {
            float splitDmg = totalBossDmg * 0.65f;
            for (int i = 0; i < squad.Count; i++) squad[i].TakeDamage(splitDmg, false);
            return;
        }

        HeroAgent target = null;
        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i].job == HeroJob.Bhayangkara && !squad[i].IsKnockedOut) { target = squad[i]; break; }
        }
        if (target == null) target = WorldMapManager.PickRandomLivingHero(squad);
        if (target != null) target.TakeDamage(totalBossDmg, false);
    }

    private void EndRaidAsFailure(RegionBossData boss, MapZoneData zone)
    {
        boss.isBossSpawned = false;
        boss.isEnraged = false;
        boss.currentHP = boss.maxHP;
        if (zone != null) RecoverKnockedOutHeroes(zone.assignedHeroes);
        OnBossRaidFailed?.Invoke(boss);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private static void RecoverKnockedOutHeroes(List<HeroAgent> squad)
    {
        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i].IsKnockedOut) squad[i].RecoverInTown();
        }
    }

    private void HandleBossVictory(RegionBossData boss, MapZoneData zone, int effectiveSquadCP, float dropBonus)
    {
        boss.isBossSpawned = false;
        boss.isEnraged = false;
        boss.currentHP = boss.maxHP;

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco != null)
        {
            eco.guildTreasuryGold += Mathf.RoundToInt(250 * Mathf.Pow(1.6f, zone.mapTier - 1));
            eco.monsterMaterials += 25 * zone.mapTier;
        }

        int bossExp = WorldMapManager.GetExpPerKill(zone.mapTier) * 15;
        for (int i = 0; i < zone.assignedHeroes.Count; i++)
        {
            if (!zone.assignedHeroes[i].IsKnockedOut) zone.assignedHeroes[i].AddExperience(bossExp);
        }

        HeroAgent receiver = WorldMapManager.FirstLivingHero(zone.assignedHeroes);
        if (LootGenerator.Instance != null && eco != null)
        {
            EquipmentItem bossDrop = LootGenerator.Instance.TryGenerateDrop(zone.mapTier, boss.recommendedBossCP, effectiveSquadCP, true, receiver, dropBonus);
            if (bossDrop != null) eco.ProcessDroppedItem(receiver, bossDrop);
        }

        EquipmentBlueprint unlockedBp = null;
        if (boss.dropBlueprint != null && !boss.dropBlueprint.isUnlocked)
        {
            boss.dropBlueprint.isUnlocked = true;
            unlockedBp = boss.dropBlueprint;
            if (!unlockedBlueprints.Contains(unlockedBp)) unlockedBlueprints.Add(unlockedBp);
        }

        RecoverKnockedOutHeroes(zone.assignedHeroes);
        OnBossDefeated?.Invoke(boss, unlockedBp);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    /// <summary>Sumpah Palapa: clears kill gauges and active raids. Blueprint unlocks are permanent and kept.</summary>
    public void ResetProgressForAscension()
    {
        for (int i = 0; i < regionBosses.Count; i++)
        {
            RegionBossData boss = regionBosses[i];
            boss.currentZoneKills = 0;
            boss.isBossSpawned = false;
            boss.isEnraged = false;
            boss.currentHP = boss.maxHP;
            OnBossProgressUpdated?.Invoke(boss);
        }
    }

    /// <summary>Restores kill progress and blueprint unlocks from save data.</summary>
    public void ApplySaveData(List<BossProgressSaveData> progress)
    {
        if (progress == null) return;
        unlockedBlueprints.Clear();
        for (int i = 0; i < progress.Count; i++)
        {
            RegionBossData boss = GetBossForZone(progress[i].targetZoneId);
            if (boss == null) continue;
            boss.currentZoneKills = Mathf.Clamp(progress[i].currentZoneKills, 0, boss.killsRequiredToSummon);
            boss.isBossSpawned = false;
            boss.currentHP = boss.maxHP;
            if (boss.dropBlueprint != null)
            {
                boss.dropBlueprint.isUnlocked = progress[i].blueprintUnlocked;
                if (boss.dropBlueprint.isUnlocked) unlockedBlueprints.Add(boss.dropBlueprint);
            }
        }
    }

    public List<BossProgressSaveData> BuildSaveData()
    {
        List<BossProgressSaveData> list = new List<BossProgressSaveData>(regionBosses.Count);
        for (int i = 0; i < regionBosses.Count; i++)
        {
            RegionBossData boss = regionBosses[i];
            list.Add(new BossProgressSaveData
            {
                targetZoneId = boss.targetZoneId,
                currentZoneKills = boss.currentZoneKills,
                blueprintUnlocked = boss.dropBlueprint != null && boss.dropBlueprint.isUnlocked
            });
        }
        return list;
    }
}
