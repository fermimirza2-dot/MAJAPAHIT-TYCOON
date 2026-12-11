using UnityEngine;
using System;
using System.Collections.Generic;

public enum DecreeType
{
    ForgeItems = 0,
    EnhanceEquipment = 1,
    DefeatRegionBoss = 2,
    SellItemsAtMarket = 3,
    RecruitHeroes = 4,
    SlayMonsters = 5,
    ReforgeSubStats = 6,
    UpgradeBuilding = 7,
    CollectGuildTax = 8
}

public enum MerchantOfferType { RajahCharms, MonsterMaterials, PamorDust, BlueprintSupplies }

/// <summary>One Wandering Spice Merchant offer. Regenerated deterministically from the window index (never saved).</summary>
public class MerchantOffer
{
    public MerchantOfferType type;
    public string title;
    public string blueprintId;
    public int amount;        // charms / materials / dust (blueprint bundle: materials)
    public int bonusDust;     // blueprint bundle only
    public long originalPrice;
    public long price;        // discounted Gobog price
}

/// <summary>
/// "Royal Decrees": 5 daily bounties tracked from existing Core events, claimed individually, plus a 5/5 chest.
/// Also runs the Wandering Spice Merchant (2-hour visit every 8 hours, UTC). Daily rollover comes from
/// SaveAndOfflineManager.OnDailyReset (UTC date check).
/// </summary>
public class RoyalDecreeQuestManager : MonoBehaviour
{
    public const int DAILY_DECREE_COUNT = 5;
    public const int MERCHANT_OFFER_COUNT = 3;
    public const float MERCHANT_DISCOUNT = 0.40f;

    public static RoyalDecreeQuestManager Instance;

    public event Action OnDecreesChanged;
    public event Action<DailyDecreeSaveData> OnDecreeCompleted;
    public event Action<string> OnRewardGranted;   // English reward summary for toasts
    public event Action OnMerchantChanged;

    public readonly List<DailyDecreeSaveData> activeDecrees = new List<DailyDecreeSaveData>(DAILY_DECREE_COUNT);
    public bool chestClaimed;

    // Merchant
    public readonly List<MerchantOffer> merchantOffers = new List<MerchantOffer>(MERCHANT_OFFER_COUNT);
    public readonly bool[] merchantPurchased = new bool[MERCHANT_OFFER_COUNT];
    public bool merchantAdUsed;
    public int MerchantWindow { get; private set; } = -1;
    public bool IsMerchantOpen { get; private set; }

    private float merchantCheckTimer;
    private const float MERCHANT_CHECK_INTERVAL = 5f;

    // Subscriptions (stored so OnDestroy can detach safely)
    private BlacksmithManager smith;
    private RegionBossManager bosses;
    private TownShopManager shop;
    private TavernRecruitmentManager tavern;
    private WorldMapManager world;
    private TownUpgradeManager town;
    private GuildEconomyManager economy;
    private SaveAndOfflineManager save;

    void Awake() => Instance = this;

    void Start()
    {
        smith = BlacksmithManager.Instance;
        if (smith != null)
        {
            smith.OnItemCrafted += HandleItemCrafted;
            smith.OnUpgradeAttempted += HandleUpgradeAttempted;
            smith.OnSubStatsRerolled += HandleSubStatsRerolled;
        }
        bosses = RegionBossManager.Instance;
        if (bosses != null) bosses.OnBossDefeated += HandleBossDefeated;
        shop = TownShopManager.Instance;
        if (shop != null) shop.OnItemSoldToHero += HandleItemSold;
        tavern = TavernRecruitmentManager.Instance;
        if (tavern != null) tavern.OnHeroHired += HandleHeroHired;
        world = WorldMapManager.Instance;
        if (world != null) world.OnMonstersSlain += HandleMonstersSlain;
        town = TownUpgradeManager.Instance;
        if (town != null) town.OnBuildingUpgraded += HandleBuildingUpgraded;
        economy = GuildEconomyManager.Instance;
        if (economy != null) economy.OnTaxCollected += HandleTaxCollected;
        save = SaveAndOfflineManager.Instance;
        if (save != null) save.OnDailyReset += HandleDailyReset;

        RefreshMerchant(DateTime.UtcNow);
    }

    void OnDestroy()
    {
        if (smith != null) { smith.OnItemCrafted -= HandleItemCrafted; smith.OnUpgradeAttempted -= HandleUpgradeAttempted; smith.OnSubStatsRerolled -= HandleSubStatsRerolled; }
        if (bosses != null) bosses.OnBossDefeated -= HandleBossDefeated;
        if (shop != null) shop.OnItemSoldToHero -= HandleItemSold;
        if (tavern != null) tavern.OnHeroHired -= HandleHeroHired;
        if (world != null) world.OnMonstersSlain -= HandleMonstersSlain;
        if (town != null) town.OnBuildingUpgraded -= HandleBuildingUpgraded;
        if (economy != null) economy.OnTaxCollected -= HandleTaxCollected;
        if (save != null) save.OnDailyReset -= HandleDailyReset;
    }

    void Update()
    {
        // Merchant window check every few seconds: DateTime is a struct, no allocation.
        merchantCheckTimer += Time.unscaledDeltaTime;
        if (merchantCheckTimer < MERCHANT_CHECK_INTERVAL) return;
        merchantCheckTimer = 0f;
        RefreshMerchant(DateTime.UtcNow);
    }

    // ------------------------------------------------------------------ Event → progress

    private void HandleItemCrafted(EquipmentItem item) => AddProgress(DecreeType.ForgeItems, 1);
    private void HandleUpgradeAttempted(EquipmentItem item, bool success) => AddProgress(DecreeType.EnhanceEquipment, 1);
    private void HandleSubStatsRerolled(EquipmentItem item, bool success, string msg) { if (success) AddProgress(DecreeType.ReforgeSubStats, 1); }
    private void HandleBossDefeated(RegionBossData boss, EquipmentBlueprint bp) => AddProgress(DecreeType.DefeatRegionBoss, 1);
    private void HandleItemSold(HeroAgent hero, EquipmentItem item, int price) => AddProgress(DecreeType.SellItemsAtMarket, 1);
    private void HandleHeroHired(HeroAgent hero) => AddProgress(DecreeType.RecruitHeroes, 1);
    private void HandleMonstersSlain(MapZoneData zone, int kills) => AddProgress(DecreeType.SlayMonsters, kills);
    private void HandleBuildingUpgraded(TownBuildingData b) => AddProgress(DecreeType.UpgradeBuilding, 1);
    private void HandleTaxCollected(int gold) => AddProgress(DecreeType.CollectGuildTax, gold);

    public void AddProgress(DecreeType type, int amount)
    {
        if (amount <= 0) return;
        bool changed = false;
        for (int i = 0; i < activeDecrees.Count; i++)
        {
            DailyDecreeSaveData d = activeDecrees[i];
            if (d.type != type || d.progress >= d.target) continue;
            d.progress = Math.Min(d.target, d.progress + amount);
            changed = true;
            if (d.progress >= d.target) OnDecreeCompleted?.Invoke(d);
        }
        if (changed) OnDecreesChanged?.Invoke();
    }

    // ------------------------------------------------------------------ Daily roll

    private void HandleDailyReset(int utcDayKey) => GenerateDailyDecrees(utcDayKey);

    /// <summary>Deterministic per UTC day: same 5 decrees after a reinstall on the same day.</summary>
    public void GenerateDailyDecrees(int utcDayKey)
    {
        activeDecrees.Clear();
        chestClaimed = false;

        List<DecreeType> pool = new List<DecreeType>((DecreeType[])Enum.GetValues(typeof(DecreeType)));
        System.Random rng = new System.Random(utcDayKey);
        float scale = GetRewardScale();

        for (int i = 0; i < DAILY_DECREE_COUNT && pool.Count > 0; i++)
        {
            int idx = rng.Next(pool.Count);
            DecreeType type = pool[idx];
            pool.RemoveAt(idx);
            activeDecrees.Add(CreateDecree(type, scale));
        }
        OnDecreesChanged?.Invoke();
    }

    private static float GetRewardScale()
    {
        int tier = SumpahPalapaPrestigeManager.Instance != null ? SumpahPalapaPrestigeManager.Instance.lifetimeHighestBossTier : 0;
        return 1f + tier * 0.5f;
    }

    private static DailyDecreeSaveData CreateDecree(DecreeType type, float scale)
    {
        DailyDecreeSaveData d = new DailyDecreeSaveData { type = type };
        int gold = Mathf.RoundToInt(150f * scale), dust = Mathf.RoundToInt(40f * scale);
        switch (type)
        {
            case DecreeType.ForgeItems: d.target = 3; d.rewardDust = dust; break;
            case DecreeType.EnhanceEquipment: d.target = 2; d.rewardGold = gold; break;
            case DecreeType.DefeatRegionBoss: d.target = 1; d.rewardCharms = 1; break;
            case DecreeType.SellItemsAtMarket: d.target = 2; d.rewardGold = gold; break;
            case DecreeType.RecruitHeroes: d.target = 1; d.rewardDust = dust; break;
            case DecreeType.SlayMonsters: d.target = 150; d.rewardGold = gold; break;
            case DecreeType.ReforgeSubStats: d.target = 1; d.rewardDust = dust; break;
            case DecreeType.UpgradeBuilding: d.target = 1; d.rewardGold = gold; break;
            case DecreeType.CollectGuildTax: d.target = Mathf.RoundToInt(500f * scale); d.rewardDust = dust; break;
        }
        return d;
    }

    public static string GetDecreeTitle(DailyDecreeSaveData d)
    {
        switch (d.type)
        {
            case DecreeType.ForgeItems: return $"Forge {d.target} Items at Besalen";
            case DecreeType.EnhanceEquipment: return $"Enhance Equipment {d.target} Times";
            case DecreeType.DefeatRegionBoss: return $"Defeat {d.target} Region Boss";
            case DecreeType.SellItemsAtMarket: return $"Sell {d.target} Items at Pasar Bubat";
            case DecreeType.RecruitHeroes: return $"Recruit {d.target} Hero at the Pendopo";
            case DecreeType.SlayMonsters: return $"Slay {d.target} Monsters";
            case DecreeType.ReforgeSubStats: return $"Reforge Sub-Stats {d.target} Time";
            case DecreeType.UpgradeBuilding: return $"Upgrade a Trowulan Building {d.target} Time";
            case DecreeType.CollectGuildTax: return $"Collect {NumberFormatter.FormatCompact(d.target)} Gobog in Guild Tax";
            default: return "Royal Decree";
        }
    }

    public static string GetRewardText(int gold, int dust, int charms)
    {
        if (gold > 0 && dust > 0) return $"{NumberFormatter.FormatCompact(gold)} Gobog + {NumberFormatter.FormatCompact(dust)} Pamor Dust" + (charms > 0 ? $" + {charms} Rajah Charms" : "");
        if (gold > 0) return $"{NumberFormatter.FormatCompact(gold)} Gobog";
        if (dust > 0) return $"{NumberFormatter.FormatCompact(dust)} Pamor Dust";
        return $"{charms} Rajah Charm" + (charms == 1 ? "" : "s");
    }

    // ------------------------------------------------------------------ Claiming

    public int CompletedCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < activeDecrees.Count; i++) if (activeDecrees[i].progress >= activeDecrees[i].target) c++;
            return c;
        }
    }

    public int ClaimedCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < activeDecrees.Count; i++) if (activeDecrees[i].claimed) c++;
            return c;
        }
    }

    public bool TryClaimDecree(int index)
    {
        if (index < 0 || index >= activeDecrees.Count) return false;
        DailyDecreeSaveData d = activeDecrees[index];
        if (d.claimed || d.progress < d.target) return false;

        d.claimed = true;
        GrantReward(d.rewardGold, d.rewardDust, d.rewardCharms, "Royal Decree fulfilled");
        OnDecreesChanged?.Invoke();
        return true;
    }

    public bool CanClaimChest => !chestClaimed && activeDecrees.Count == DAILY_DECREE_COUNT && ClaimedCount == DAILY_DECREE_COUNT;

    public bool TryClaimDailyChest()
    {
        if (!CanClaimChest) return false;
        chestClaimed = true;
        float scale = GetRewardScale();
        GrantReward(Mathf.RoundToInt(500f * scale), Mathf.RoundToInt(120f * scale), 2, "Royal Treasure Chest opened");
        OnDecreesChanged?.Invoke();
        return true;
    }

    private void GrantReward(int gold, int dust, int charms, string reason)
    {
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco != null)
        {
            eco.guildTreasuryGold += gold;
            eco.enhancementDust += dust;
            eco.protectionScrolls += charms;
        }
        OnRewardGranted?.Invoke($"{reason}: +{GetRewardText(gold, dust, charms)}");
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    // ------------------------------------------------------------------ Wandering Spice Merchant

    public void RefreshMerchant(DateTime utcNow)
    {
        bool open;
        double secondsLeft;
        int window = EconomyBalanceExtensions.GetMerchantWindow(utcNow, out open, out secondsLeft);
        bool changed = open != IsMerchantOpen || window != MerchantWindow;
        IsMerchantOpen = open;

        if (window != MerchantWindow)
        {
            MerchantWindow = window;
            Array.Clear(merchantPurchased, 0, merchantPurchased.Length);
            merchantAdUsed = false;
            GenerateMerchantOffers(window);
        }
        if (changed) OnMerchantChanged?.Invoke();
    }

    public static double GetMerchantSecondsUntilChange(out bool isOpen)
    {
        double seconds;
        EconomyBalanceExtensions.GetMerchantWindow(DateTime.UtcNow, out isOpen, out seconds);
        return seconds;
    }

    private void GenerateMerchantOffers(int window)
    {
        merchantOffers.Clear();
        System.Random rng = new System.Random(window * 7919 + 17);
        List<EquipmentBlueprint> unlocked = RegionBossManager.Instance != null ? RegionBossManager.Instance.unlockedBlueprints : null;
        int tier = Mathf.Max(1, SumpahPalapaPrestigeManager.Instance != null ? SumpahPalapaPrestigeManager.Instance.lifetimeHighestBossTier : 1);
        long goldUnit = WorldMapManager.GetGoldPerKill(tier) * 10L;

        List<MerchantOfferType> pool = new List<MerchantOfferType> { MerchantOfferType.RajahCharms, MerchantOfferType.MonsterMaterials, MerchantOfferType.PamorDust };
        if (unlocked != null && unlocked.Count > 0) pool.Add(MerchantOfferType.BlueprintSupplies);

        for (int i = 0; i < MERCHANT_OFFER_COUNT && pool.Count > 0; i++)
        {
            int pick = rng.Next(pool.Count);
            MerchantOfferType type = pool[pick];
            pool.RemoveAt(pick);

            MerchantOffer offer = new MerchantOffer { type = type };
            switch (type)
            {
                case MerchantOfferType.RajahCharms:
                    offer.amount = 2; offer.title = "2x Rajah Charms"; offer.originalPrice = 900; break;
                case MerchantOfferType.MonsterMaterials:
                    offer.amount = 40 * tier; offer.title = $"{offer.amount} Monster Materials"; offer.originalPrice = goldUnit * 2; break;
                case MerchantOfferType.PamorDust:
                    offer.amount = 60 * tier; offer.title = $"{offer.amount} Pamor Dust"; offer.originalPrice = goldUnit * 2; break;
                case MerchantOfferType.BlueprintSupplies:
                    EquipmentBlueprint bp = unlocked[rng.Next(unlocked.Count)];
                    offer.blueprintId = bp.blueprintId;
                    offer.amount = 10 * bp.tier * 2; // two blueprint crafts' worth of materials
                    offer.bonusDust = 20 * bp.tier;
                    offer.title = $"{bp.blueprintName} Supply Bundle";
                    offer.originalPrice = 150L * bp.tier * 4;
                    break;
            }
            offer.price = (long)Math.Round(offer.originalPrice * (1.0 - MERCHANT_DISCOUNT));
            merchantOffers.Add(offer);
        }
    }

    public bool TryBuyMerchantOfferWithGobog(int index)
    {
        if (!CanBuyOffer(index)) return false;
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        MerchantOffer offer = merchantOffers[index];
        if (eco == null || eco.guildTreasuryGold < offer.price) return false;

        eco.guildTreasuryGold -= offer.price;
        DeliverOffer(index);
        return true;
    }

    /// <summary>One offer per merchant visit may be taken for a rewarded ad instead of Gobog.</summary>
    public void TryBuyMerchantOfferWithAd(int index, Action<bool> onComplete)
    {
        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (!CanBuyOffer(index) || merchantAdUsed || iap == null)
        {
            onComplete?.Invoke(false);
            return;
        }

        iap.RequestRewardedBonus(() =>
        {
            if (!CanBuyOffer(index) || merchantAdUsed) { onComplete?.Invoke(false); return; }
            merchantAdUsed = true;
            DeliverOffer(index);
            onComplete?.Invoke(true);
        }, () => onComplete?.Invoke(false));
    }

    public bool CanBuyOffer(int index) => IsMerchantOpen && index >= 0 && index < merchantOffers.Count && !merchantPurchased[index];

    private void DeliverOffer(int index)
    {
        MerchantOffer offer = merchantOffers[index];
        merchantPurchased[index] = true;
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco != null)
        {
            switch (offer.type)
            {
                case MerchantOfferType.RajahCharms: eco.protectionScrolls += offer.amount; break;
                case MerchantOfferType.MonsterMaterials: eco.monsterMaterials += offer.amount; break;
                case MerchantOfferType.PamorDust: eco.enhancementDust += offer.amount; break;
                case MerchantOfferType.BlueprintSupplies: eco.monsterMaterials += offer.amount; eco.enhancementDust += offer.bonusDust; break;
            }
        }
        OnRewardGranted?.Invoke($"The Spice Merchant hands over {offer.title}!");
        OnMerchantChanged?.Invoke();
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    // ------------------------------------------------------------------ Save

    public DecreeSaveData BuildSaveData()
    {
        DecreeSaveData data = new DecreeSaveData
        {
            active = new List<DailyDecreeSaveData>(activeDecrees),
            chestClaimed = chestClaimed,
            merchantWindow = MerchantWindow,
            merchantPurchased = new List<bool>(merchantPurchased),
            merchantAdUsed = merchantAdUsed
        };
        return data;
    }

    public void ApplySaveData(DecreeSaveData data)
    {
        if (data == null) return;
        activeDecrees.Clear();
        if (data.active != null)
        {
            foreach (var d in data.active)
            {
                if (d == null) continue;
                d.target = Math.Max(1, d.target);
                d.progress = Mathf.Clamp(d.progress, 0, d.target);
                activeDecrees.Add(d);
            }
        }
        chestClaimed = data.chestClaimed;

        // Keep purchases only if the saved visit is still the current one.
        bool open;
        double unused;
        int currentWindow = EconomyBalanceExtensions.GetMerchantWindow(DateTime.UtcNow, out open, out unused);
        MerchantWindow = -1;
        RefreshMerchant(DateTime.UtcNow);
        if (data.merchantWindow == currentWindow && data.merchantPurchased != null)
        {
            for (int i = 0; i < MERCHANT_OFFER_COUNT && i < data.merchantPurchased.Count; i++) merchantPurchased[i] = data.merchantPurchased[i];
            merchantAdUsed = data.merchantAdUsed;
        }
        OnDecreesChanged?.Invoke();
        OnMerchantChanged?.Invoke();
    }
}
