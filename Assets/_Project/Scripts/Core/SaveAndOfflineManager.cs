using UnityEngine;
using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

/// <summary>
/// Runs after the other managers (execution order 100) so every singleton exists before loading.
/// Heroes are rebuilt from save data through TavernRecruitmentManager.
/// </summary>
[DefaultExecutionOrder(100)]
public class SaveAndOfflineManager : MonoBehaviour
{
    public const float AUTO_SAVE_INTERVAL = 30f;
    /// <summary>Simulated seconds per offline hunt tick (live sim ticks every 2s; offline is deliberately slower).</summary>
    public const double OFFLINE_TICK_SECONDS = 4.0;
    public const double MIN_OFFLINE_SECONDS = 60.0;
    private const int MAX_OFFLINE_LOOT_ROLLS_PER_ZONE = 25;

    public static SaveAndOfflineManager Instance;

    public event Action<OfflineRewardSummary> OnOfflineRewardsCalculated;
    /// <summary>Raised once after the save file was applied (or no save exists). Safe point for first-launch logic.</summary>
    public event Action OnLoadCompleted;
    /// <summary>Raised once per new UTC day (yyyyMMdd key): Royal Decrees reroll, Pasar Bubat Hot Demand changes.</summary>
    public event Action<int> OnDailyReset;

    public float maxOfflineHours = 12f;
    public float offlineEfficiency = 0.80f;

    public bool HasLoaded { get; private set; }

    /// <summary>FTUE state (read/written by the UI tutorial controller; lives here so Core never references UI).</summary>
    public TutorialSaveData tutorial = new TutorialSaveData();
    public int lastDailyResetUtcDay;

    private float autoSaveTimer = 0f;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "majapahit_tycoon_save.json");
    private string TempFilePath => SaveFilePath + ".tmp";
    private string BackupFilePath => SaveFilePath + ".bak";

    void Awake() => Instance = this;
    void Start() => LoadGame();

    void Update()
    {
        autoSaveTimer += Time.deltaTime;
        if (autoSaveTimer >= AUTO_SAVE_INTERVAL)
        {
            autoSaveTimer = 0f;
            CheckDailyRollover(DateTime.UtcNow);
            SaveGame();
        }
    }

    void OnApplicationPause(bool pauseStatus) { if (pauseStatus) SaveGame(); }
    void OnApplicationQuit() => SaveGame();

    // ------------------------------------------------------------------ Save

    public void SaveGame()
    {
        // Never overwrite a real save with an empty session before it was loaded.
        if (!HasLoaded) return;

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco == null) return;

        GameSaveData data = new GameSaveData
        {
            lastSaveTimestampUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            guildTreasuryGold = eco.guildTreasuryGold,
            enhancementDust = eco.enhancementDust,
            monsterMaterials = eco.monsterMaterials,
            protectionScrolls = eco.protectionScrolls,
            autoSalvageThreshold = eco.autoSalvageThreshold,
            iapEntitlements = MonetizationAndIAPManager.Instance != null ? MonetizationAndIAPManager.Instance.entitlements : new PlayerIAPEntitlements(),
            shopRackItems = TownShopManager.Instance != null ? new List<EquipmentItem>(TownShopManager.Instance.shopDisplayRack) : new List<EquipmentItem>()
        };

        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        WorldMapManager world = WorldMapManager.Instance;
        if (tavern != null)
        {
            foreach (var hero in tavern.hiredHeroes)
            {
                if (hero == null) continue;
                MapZoneData zone = world != null ? world.FindZoneContainingHero(hero) : null;
                HeroSaveData hData = new HeroSaveData
                {
                    heroName = hero.heroName,
                    job = hero.job,
                    grade = hero.grade,
                    level = hero.level,
                    experience = hero.experience,
                    personalGold = hero.personalGold,
                    baseAttack = hero.baseAttack,
                    currentHP = hero.currentHP,
                    maxHP = hero.maxHP,
                    traits = new List<HeroTrait>(hero.traits),
                    assignedZoneId = zone != null ? zone.zoneId : ""
                };
                foreach (var kvp in hero.equippedItems)
                {
                    if (kvp.Value != null) hData.equippedItemsList.Add(kvp.Value);
                }
                data.heroes.Add(hData);
            }
        }

        if (TownUpgradeManager.Instance != null)
        {
            foreach (var b in TownUpgradeManager.Instance.buildings)
                data.buildings.Add(new BuildingSaveData { buildingType = b.buildingType, level = b.level });
        }

        if (RegionBossManager.Instance != null) data.bossProgress = RegionBossManager.Instance.BuildSaveData();
        if (SumpahPalapaPrestigeManager.Instance != null) data.prestige = SumpahPalapaPrestigeManager.Instance.BuildSaveData();
        if (RoyalDecreeQuestManager.Instance != null) data.decrees = RoyalDecreeQuestManager.Instance.BuildSaveData();
        data.tutorial = tutorial;
        data.lastDailyResetUtcDay = lastDailyResetUtcDay;

        try
        {
            // Atomic write: a crash mid-save can never corrupt the previous file.
            File.WriteAllText(TempFilePath, JsonUtility.ToJson(data));
            if (File.Exists(SaveFilePath))
            {
                File.Copy(SaveFilePath, BackupFilePath, true);
                File.Delete(SaveFilePath);
            }
            File.Move(TempFilePath, SaveFilePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Majapahit Tycoon] Save failed: {e.Message}");
        }
    }

    // ------------------------------------------------------------------ Load

    public void LoadGame()
    {
        if (HasLoaded) return;

        GameSaveData data = TryReadSave(SaveFilePath) ?? TryReadSave(BackupFilePath);
        if (data != null) ApplySaveData(data);

        HasLoaded = true;
        CheckDailyRollover(DateTime.UtcNow);
        OnLoadCompleted?.Invoke();

        if (data != null) GrantOfflineRewardsSince(data.lastSaveTimestampUtc);
    }

    private static GameSaveData TryReadSave(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogError($"[Majapahit Tycoon] Could not read save '{Path.GetFileName(path)}': {e.Message}");
            return null;
        }
    }

    /// <summary>Fires OnDailyReset when the UTC date changed since the last reset (also on first launch).</summary>
    public bool CheckDailyRollover(DateTime utcNow)
    {
        int today = EconomyBalanceExtensions.GetUtcDayKey(utcNow);
        if (today == lastDailyResetUtcDay) return false;
        lastDailyResetUtcDay = today;
        OnDailyReset?.Invoke(today);
        return true;
    }

    private void ApplySaveData(GameSaveData data)
    {
        // ---- Phase 6 data (safe defaults for v3 and older files)
        if (SumpahPalapaPrestigeManager.Instance != null) SumpahPalapaPrestigeManager.Instance.ApplySaveData(data.prestige);
        lastDailyResetUtcDay = data.lastDailyResetUtcDay;
        tutorial = data.tutorial ?? new TutorialSaveData();
        if (data.saveVersion < 4) tutorial.isTutorialCompleted = true; // existing players skip the new-player guide

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco != null)
        {
            eco.guildTreasuryGold = data.guildTreasuryGold;
            eco.enhancementDust = data.enhancementDust;
            eco.monsterMaterials = data.monsterMaterials;
            eco.protectionScrolls = data.protectionScrolls;
            eco.autoSalvageThreshold = data.autoSalvageThreshold;
        }

        if (data.shopRackItems != null)
        {
            foreach (var item in data.shopRackItems) PassiveLibrary.MigrateItem(item);
        }
        if (TownShopManager.Instance != null) TownShopManager.Instance.ReplaceRack(data.shopRackItems);

        if (TownUpgradeManager.Instance != null && data.buildings != null)
        {
            foreach (var b in data.buildings) TownUpgradeManager.Instance.SetBuildingLevel(b.buildingType, b.level);
        }

        if (RegionBossManager.Instance != null) RegionBossManager.Instance.ApplySaveData(data.bossProgress);

        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (data.iapEntitlements != null && iap != null)
        {
            iap.entitlements = data.iapEntitlements;
            iap.ApplyVipBenefits();
        }

        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        if (tavern != null && data.heroes != null)
        {
            foreach (var hData in data.heroes) tavern.RespawnHeroFromSave(hData);
        }

        // After bosses/blueprints: the Spice Merchant's Blueprint bundle needs the unlocked list.
        if (RoyalDecreeQuestManager.Instance != null) RoyalDecreeQuestManager.Instance.ApplySaveData(data.decrees);
    }

    // ------------------------------------------------------------------ Offline rewards

    private void GrantOfflineRewardsSince(string lastSaveTimestampUtc)
    {
        DateTime lastTime;
        if (!DateTime.TryParse(lastSaveTimestampUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out lastTime)) return;

        double totalSeconds = (DateTime.UtcNow - lastTime.ToUniversalTime()).TotalSeconds;
        if (totalSeconds < MIN_OFFLINE_SECONDS) return; // also rejects clocks moved backwards

        double cappedSeconds = Math.Min(totalSeconds, maxOfflineHours * 3600.0);
        CalculateAndGrantOfflineRewards(cappedSeconds);
    }

    private void CalculateAndGrantOfflineRewards(double secondsOffline)
    {
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        WorldMapManager world = WorldMapManager.Instance;
        if (eco == null || world == null) return;

        OfflineRewardSummary summary = new OfflineRewardSummary { secondsOffline = secondsOffline };
        // Gajah Mada's Logistics adds to the base / VIP efficiency.
        float efficiency = offlineEfficiency + SumpahPalapaPrestigeManager.OfflineEfficiencyBonus;
        int totalTicks = (int)Math.Floor(secondsOffline / OFFLINE_TICK_SECONDS * efficiency);

        foreach (var zone in world.allZones)
        {
            HeroAgent hunter = WorldMapManager.FirstLivingHero(zone.assignedHeroes);
            if (hunter == null) continue;

            float dropBonus, unusedReduction;
            int squadCP = SquadSynergyCalculator.CalculateEffectiveSquadCP(zone.assignedHeroes, zone.hazard, out dropBonus, out unusedReduction);
            float powerRatio = (float)squadCP / Mathf.Max(1, zone.recommendedCP);
            float winChance = Mathf.Clamp(powerRatio * 0.70f, 0.05f, 0.95f);

            // Same passive rules as the live sim: venom finishes, Ocean Gale twin kills, Smith's Oath bursts.
            float killsPerTick = WorldMapManager.GetExpectedKillsPerTick(zone.assignedHeroes, winChance);
            float goldMult = hunter.GetTraitMultiplier(HeroTraitType.Greedy, 0.25f) * (1f + hunter.Passives.goldFindBonus);

            // Expedition Rations (T5+) for the whole absence. If the treasury plus this zone's expected tax can't cover
            // them, the squad hunted at 85% efficiency (approximated on kills) and spent whatever was available.
            long rationCost = (long)totalTicks * EconomyBalanceExtensions.GetRationPerHero(zone.mapTier) * WorldMapManager.CountLivingHeroes(zone.assignedHeroes);
            if (rationCost > 0)
            {
                double expectedTax = totalTicks * killsPerTick * WorldMapManager.GetGoldPerKill(zone.mapTier) * goldMult * eco.GetCurrentTaxRate();
                if (eco.guildTreasuryGold + expectedTax < rationCost)
                {
                    killsPerTick *= EconomyBalanceExtensions.UNSUPPLIED_EFFICIENCY;
                    summary.rationsShort = true;
                }
            }

            int estimatedKills = Mathf.RoundToInt(totalTicks * killsPerTick);
            if (estimatedKills <= 0) continue;

            long grossGold = (long)(estimatedKills * WorldMapManager.GetGoldPerKill(zone.mapTier) * (double)goldMult);
            summary.goldEarned += eco.AddHeroGoldAndTax(hunter, (int)Math.Min(int.MaxValue, grossGold));

            if (rationCost > 0)
            {
                long paid = Math.Min(rationCost, eco.guildTreasuryGold);
                eco.guildTreasuryGold -= paid;
                summary.rationsPaid += paid;
                summary.goldEarned -= paid;
            }

            int mats = Mathf.RoundToInt(estimatedKills * 0.35f * zone.mapTier);
            summary.materialsEarned += mats;
            eco.monsterMaterials += mats;

            for (int i = 0; i < zone.assignedHeroes.Count; i++)
                zone.assignedHeroes[i].TickPassiveRegen((float)secondsOffline);

            int exp = estimatedKills * WorldMapManager.GetExpPerKill(zone.mapTier);
            summary.expEarnedPerHero = Mathf.Max(summary.expEarnedPerHero, exp);
            for (int i = 0; i < zone.assignedHeroes.Count; i++)
            {
                if (!zone.assignedHeroes[i].IsKnockedOut) zone.assignedHeroes[i].AddExperience(exp);
            }

            if (RegionBossManager.Instance != null) RegionBossManager.Instance.RegisterMonsterKill(zone.zoneId, estimatedKills);

            int lootRolls = Mathf.Min(MAX_OFFLINE_LOOT_ROLLS_PER_ZONE, estimatedKills / 10);
            if (LootGenerator.Instance == null) lootRolls = 0;
            for (int r = 0; r < lootRolls; r++)
            {
                EquipmentItem drop = LootGenerator.Instance.TryGenerateDrop(zone.mapTier, zone.recommendedCP, squadCP, false, hunter, dropBonus);
                if (drop == null) continue;

                if (drop.rarity <= eco.autoSalvageThreshold)
                {
                    summary.dustEarned += eco.SalvageItem(drop);
                }
                else
                {
                    summary.rareItemsFound.Add(drop);
                    hunter.TryEquipBetterItem(drop);
                }
            }
        }

        summary.goldEarned = Math.Max(0L, summary.goldEarned); // net of rations; the popup never shows a loss
        OnOfflineRewardsCalculated?.Invoke(summary);
        SaveGame();
    }

    /// <summary>Developer helper: wipes the local save (Editor menu / debug panels).</summary>
    public void DeleteSaveFile()
    {
        try
        {
            if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
            if (File.Exists(BackupFilePath)) File.Delete(BackupFilePath);
            if (File.Exists(TempFilePath)) File.Delete(TempFilePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Majapahit Tycoon] Could not delete save: {e.Message}");
        }
    }
}
