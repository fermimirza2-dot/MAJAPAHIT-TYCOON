using UnityEngine;
using System;
using System.Collections.Generic;

public enum PrestigeNode
{
    WilwatiktaTreasury = 0, // +15% Guild Tax & shop income into the treasury per rank
    EmpuMastery = 1,        // +10% forge rarity odds & -10% forge cost per rank
    NusantaraVanguard = 2,  // +10% global squad CP per rank
    GajahMadaLogistics = 3  // +2 starting Rajah Charms & +10% offline efficiency per rank
}

/// <summary>
/// "Sumpah Palapa" Kingdom Ascension. After clearing a T8+ Region Boss the player may reset the run's economy
/// (treasury, materials, buildings, boss kill progress) for Surya Seals, spent on a permanent 4-node tech tree.
/// Heroes, gear, Pamor Dust, Rajah Charms, unlocked Blueprints and IAP entitlements are always kept.
/// </summary>
public class SumpahPalapaPrestigeManager : MonoBehaviour
{
    public const int ASCENSION_UNLOCK_TIER = 8;
    public const long STARTING_TREASURY_GOLD = 500;
    public const int STARTING_MONSTER_MATERIALS = 100;
    public const int SEALS_PER_BOSS_TIER = 3;
    public const double TAX_PER_SEAL_SQUARED = 1000.0; // seals from tax = floor(sqrt(runTax / 1000))

    public static readonly int[] MaxRanks = { 10, 5, 10, 5 };
    public static readonly int[] BaseNodeCost = { 8, 10, 8, 6 };
    public static readonly string[] NodeNames = { "Wilwatikta Treasury", "Empu Mastery", "Nusantara Vanguard", "Gajah Mada's Logistics" };
    public static readonly string[] NodeDescriptions =
    {
        "+15% Guild Tax & Pasar Bubat income per rank",
        "+10% forge rarity odds & -10% forging cost per rank",
        "+10% Global Squad CP per rank",
        "+2 starting Rajah Charms & +10% offline efficiency per rank"
    };

    public static SumpahPalapaPrestigeManager Instance;

    public event Action<int> OnAscended;                       // seals gained
    public event Action<PrestigeNode, int> OnNodeUpgraded;     // node, new rank
    public event Action OnAscensionUnlocked;

    [Header("Permanent")]
    public int suryaSeals;
    public int totalAscensions;
    public int lifetimeHighestBossTier;
    public int[] nodeRanks = new int[4];

    [Header("Current Run")]
    public long runTaxEarned;
    public int runHighestBossTier;

    private GuildEconomyManager subscribedEconomy;
    private RegionBossManager subscribedBosses;

    void Awake() => Instance = this;

    void Start()
    {
        subscribedEconomy = GuildEconomyManager.Instance;
        if (subscribedEconomy != null) subscribedEconomy.OnTaxCollected += HandleTaxCollected;
        subscribedBosses = RegionBossManager.Instance;
        if (subscribedBosses != null) subscribedBosses.OnBossDefeated += HandleBossDefeated;
    }

    void OnDestroy()
    {
        if (subscribedEconomy != null) subscribedEconomy.OnTaxCollected -= HandleTaxCollected;
        if (subscribedBosses != null) subscribedBosses.OnBossDefeated -= HandleBossDefeated;
    }

    // ------------------------------------------------------------------ Static modifiers (safe when no instance exists)

    public static int GetRank(PrestigeNode node)
    {
        SumpahPalapaPrestigeManager m = Instance;
        return m != null && m.nodeRanks != null && m.nodeRanks.Length > (int)node ? m.nodeRanks[(int)node] : 0;
    }

    /// <summary>Multiplier on Gobog entering the treasury from guild tax and Pasar Bubat sales.</summary>
    public static float TreasuryIncomeMultiplier => 1f + 0.15f * GetRank(PrestigeNode.WilwatiktaTreasury);
    public static float ForgeRarityMultiplier => 1f + 0.10f * GetRank(PrestigeNode.EmpuMastery);
    public static float ForgeCostMultiplier => Mathf.Max(0.5f, 1f - 0.10f * GetRank(PrestigeNode.EmpuMastery));
    public static float SquadCPMultiplier => 1f + 0.10f * GetRank(PrestigeNode.NusantaraVanguard);
    public static float OfflineEfficiencyBonus => 0.10f * GetRank(PrestigeNode.GajahMadaLogistics);
    public static int StartingCharmBonus => 2 * GetRank(PrestigeNode.GajahMadaLogistics);

    // ------------------------------------------------------------------ Tracking

    private void HandleTaxCollected(int treasuryGold) => runTaxEarned += Math.Max(0, treasuryGold);

    private void HandleBossDefeated(RegionBossData boss, EquipmentBlueprint bp)
    {
        int tier = GetBossTier(boss);
        if (tier <= 0) return;
        RegisterBossClear(tier);
    }

    public void RegisterBossClear(int tier)
    {
        bool wasUnlocked = CanAscend;
        if (tier > runHighestBossTier) runHighestBossTier = tier;
        if (tier > lifetimeHighestBossTier) lifetimeHighestBossTier = tier;
        if (!wasUnlocked && CanAscend) OnAscensionUnlocked?.Invoke();
    }

    private static int GetBossTier(RegionBossData boss)
    {
        if (boss == null || WorldMapManager.Instance == null) return 0;
        MapZoneData zone = WorldMapManager.Instance.GetZone(boss.targetZoneId);
        return zone != null ? zone.mapTier : 0;
    }

    // ------------------------------------------------------------------ Ascension

    public bool CanAscend => runHighestBossTier >= ASCENSION_UNLOCK_TIER;

    public static int CalculateSeals(long runTax, int highestBossTier)
    {
        if (highestBossTier < ASCENSION_UNLOCK_TIER) return 0;
        int fromTax = (int)Math.Floor(Math.Sqrt(Math.Max(0L, runTax) / TAX_PER_SEAL_SQUARED));
        return fromTax + highestBossTier * SEALS_PER_BOSS_TIER;
    }

    public int PreviewSeals() => CalculateSeals(runTaxEarned, runHighestBossTier);

    /// <summary>Resets the run economy and grants Surya Seals. Returns seals gained (0 = not allowed).</summary>
    public int Ascend()
    {
        if (!CanAscend) return 0;
        int gained = PreviewSeals();

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco != null)
        {
            eco.guildTreasuryGold = STARTING_TREASURY_GOLD;
            eco.monsterMaterials = STARTING_MONSTER_MATERIALS;
            eco.protectionScrolls += StartingCharmBonus; // Gajah Mada's Logistics: a new campaign starts well supplied
            // Kept on purpose: enhancementDust, protectionScrolls, autoSalvageThreshold.
        }

        TownUpgradeManager town = TownUpgradeManager.Instance;
        if (town != null)
        {
            foreach (TownBuildingData b in town.buildings) b.level = 1;
        }

        RegionBossManager bosses = RegionBossManager.Instance;
        if (bosses != null) bosses.ResetProgressForAscension();

        suryaSeals += gained;
        totalAscensions++;
        runTaxEarned = 0;
        runHighestBossTier = 0;

        OnAscended?.Invoke(gained);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
        return gained;
    }

    // ------------------------------------------------------------------ Tech tree

    public static int GetNodeCost(PrestigeNode node, int currentRank) => BaseNodeCost[(int)node] * (currentRank + 1);

    public bool IsNodeMaxed(PrestigeNode node) => nodeRanks[(int)node] >= MaxRanks[(int)node];

    public bool TryUpgradeNode(PrestigeNode node)
    {
        EnsureRankArray();
        int idx = (int)node;
        if (IsNodeMaxed(node)) return false;

        int cost = GetNodeCost(node, nodeRanks[idx]);
        if (suryaSeals < cost) return false;

        suryaSeals -= cost;
        nodeRanks[idx]++;
        OnNodeUpgraded?.Invoke(node, nodeRanks[idx]);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
        return true;
    }

    private void EnsureRankArray()
    {
        if (nodeRanks == null || nodeRanks.Length != 4)
        {
            int[] fixedRanks = new int[4];
            if (nodeRanks != null) Array.Copy(nodeRanks, fixedRanks, Math.Min(4, nodeRanks.Length));
            nodeRanks = fixedRanks;
        }
    }

    // ------------------------------------------------------------------ Save

    public PrestigeSaveData BuildSaveData()
    {
        EnsureRankArray();
        return new PrestigeSaveData
        {
            suryaSeals = suryaSeals,
            totalAscensions = totalAscensions,
            lifetimeHighestBossTier = lifetimeHighestBossTier,
            runTaxEarned = runTaxEarned,
            runHighestBossTier = runHighestBossTier,
            nodeRanks = new List<int>(nodeRanks)
        };
    }

    public void ApplySaveData(PrestigeSaveData data)
    {
        if (data == null) return;
        suryaSeals = Math.Max(0, data.suryaSeals);
        totalAscensions = Math.Max(0, data.totalAscensions);
        lifetimeHighestBossTier = Math.Max(0, data.lifetimeHighestBossTier);
        runTaxEarned = Math.Max(0L, data.runTaxEarned);
        runHighestBossTier = Math.Max(0, data.runHighestBossTier);

        nodeRanks = new int[4];
        if (data.nodeRanks != null)
        {
            for (int i = 0; i < 4 && i < data.nodeRanks.Count; i++)
                nodeRanks[i] = Mathf.Clamp(data.nodeRanks[i], 0, MaxRanks[i]);
        }
    }
}
