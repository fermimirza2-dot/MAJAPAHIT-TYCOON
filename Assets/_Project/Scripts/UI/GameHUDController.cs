using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class GameHUDController : MonoBehaviour
{
    public static GameHUDController Instance;

    private const float HUD_REFRESH_INTERVAL = 0.25f;
    private const string STARTER_ZONE_ID = "zone_t1";

    [Header("Top Bar Resources")]
    public TMP_Text goldText;
    public TMP_Text materialText;
    public TMP_Text dustText;
    public TMP_Text scrollText;
    public TMP_Text heroCapacityText;

    [Header("Active Zone Info")]
    public TMP_Text currentZoneNameText;
    public TMP_Text zoneRecommendedCPText;
    public TMP_Text currentSquadCPText;
    public Slider bossSummonProgressBar;
    public Button summonBossButton;
    public Image zoneThumbnailImage;
    public Image zoneHazardIconImage;
    public Image bossPortraitImage;

    [Header("Main Navigation Panels")]
    public GameObject worldMapPanel;
    public GameObject tavernPanel;
    public GameObject blacksmithPanel;
    public GameObject townUpgradePanel;
    public GameObject iapShopPanel;
    public GameObject royalDecreesPanel;
    public GameObject ascensionPanel;

    [Header("Compact HUD Buttons (Phase 6)")]
    public TMP_Text decreesButtonLabel;
    public TMP_Text ascensionButtonLabel;

    [Header("Offline Rewards Popup")]
    public GameObject offlineRewardPopup;
    public TMP_Text offlineDurationText;
    public TMP_Text offlineGoldText;
    public TMP_Text offlineMaterialText;
    public Button claim1xButton;
    public Button claim2xAdOrVipButton;

    [Header("Toast Notification Banner")]
    public GameObject toastBannerObj;
    public TMP_Text toastMessageText;

    [Header("First Launch")]
    [Tooltip("Hire a free Bhayangkara + Pemanah on a fresh save so Play Mode is instantly playable.")]
    public bool autoHireStarterHeroes = true;

    private Coroutine toastCoroutine;
    private static readonly WaitForSeconds ToastDelay = new WaitForSeconds(3.2f);
    private OfflineRewardSummary pendingOfflineReward;
    private float hudTimer;

    // Cached values: text is only rebuilt when the underlying number changes.
    private long lastGold = long.MinValue;
    private int lastMaterials = int.MinValue, lastDust = int.MinValue, lastScrolls = int.MinValue;
    private int lastHired = -1, lastCapacity = -1;
    private int lastSquadCP = int.MinValue;
    private MapZoneData lastZone;
    private bool lastBossActive;

    void Awake() => Instance = this;

    void Start()
    {
        if (BlacksmithManager.Instance != null)
        {
            BlacksmithManager.Instance.OnItemCrafted += HandleItemCrafted;
            BlacksmithManager.Instance.OnItemUpgraded += HandleItemUpgraded;
        }
        if (RegionBossManager.Instance != null)
        {
            RegionBossManager.Instance.OnBossSpawned += HandleBossSpawned;
            RegionBossManager.Instance.OnBossDefeated += HandleBossDefeated;
            RegionBossManager.Instance.OnBossRaidFailed += HandleBossRaidFailed;
        }
        if (TownUpgradeManager.Instance != null)
            TownUpgradeManager.Instance.OnBuildingUpgraded += HandleBuildingUpgraded;
        if (WorldMapManager.Instance != null)
            WorldMapManager.Instance.OnViewedZoneChanged += HandleViewedZoneChanged;
        if (MonetizationAndIAPManager.Instance != null)
            MonetizationAndIAPManager.Instance.OnPurchaseFailed += HandlePurchaseFailed;
        if (RoyalDecreeQuestManager.Instance != null)
        {
            RoyalDecreeQuestManager.Instance.OnRewardGranted += ShowToast;
            RoyalDecreeQuestManager.Instance.OnDecreeCompleted += HandleDecreeCompleted;
            RoyalDecreeQuestManager.Instance.OnDecreesChanged += RefreshCompactButtons;
        }
        if (SumpahPalapaPrestigeManager.Instance != null)
        {
            SumpahPalapaPrestigeManager.Instance.OnAscensionUnlocked += HandleAscensionUnlocked;
            SumpahPalapaPrestigeManager.Instance.OnAscended += HandleAscendedSeals;
        }
        if (WorldMapManager.Instance != null)
            WorldMapManager.Instance.OnZoneUnderSupplied += HandleZoneUnderSupplied;

        SaveAndOfflineManager save = SaveAndOfflineManager.Instance;
        if (save != null)
        {
            save.OnOfflineRewardsCalculated += ShowOfflineRewardPopup;
            // Starter heroes must wait for the save to load, otherwise they would duplicate a saved roster.
            if (save.HasLoaded) TryHireStarterHeroes();
            else save.OnLoadCompleted += TryHireStarterHeroes;
        }
        else
        {
            TryHireStarterHeroes();
        }

        // summonBossButton is wired as a persistent listener by MajapahitUIBuilderEditor (no runtime AddListener, avoids double calls).

        if (toastBannerObj != null) toastBannerObj.SetActive(false);
        if (offlineRewardPopup != null && pendingOfflineReward == null) offlineRewardPopup.SetActive(false);

        CloseAllPanels();
        SetupOfflinePopupButtons();
        RefreshHUD();
        RefreshCompactButtons();
    }

    void OnDestroy()
    {
        if (BlacksmithManager.Instance != null)
        {
            BlacksmithManager.Instance.OnItemCrafted -= HandleItemCrafted;
            BlacksmithManager.Instance.OnItemUpgraded -= HandleItemUpgraded;
        }
        if (RegionBossManager.Instance != null)
        {
            RegionBossManager.Instance.OnBossSpawned -= HandleBossSpawned;
            RegionBossManager.Instance.OnBossDefeated -= HandleBossDefeated;
            RegionBossManager.Instance.OnBossRaidFailed -= HandleBossRaidFailed;
        }
        if (TownUpgradeManager.Instance != null)
            TownUpgradeManager.Instance.OnBuildingUpgraded -= HandleBuildingUpgraded;
        if (WorldMapManager.Instance != null)
            WorldMapManager.Instance.OnViewedZoneChanged -= HandleViewedZoneChanged;
        if (MonetizationAndIAPManager.Instance != null)
            MonetizationAndIAPManager.Instance.OnPurchaseFailed -= HandlePurchaseFailed;
        if (RoyalDecreeQuestManager.Instance != null)
        {
            RoyalDecreeQuestManager.Instance.OnRewardGranted -= ShowToast;
            RoyalDecreeQuestManager.Instance.OnDecreeCompleted -= HandleDecreeCompleted;
            RoyalDecreeQuestManager.Instance.OnDecreesChanged -= RefreshCompactButtons;
        }
        if (SumpahPalapaPrestigeManager.Instance != null)
        {
            SumpahPalapaPrestigeManager.Instance.OnAscensionUnlocked -= HandleAscensionUnlocked;
            SumpahPalapaPrestigeManager.Instance.OnAscended -= HandleAscendedSeals;
        }
        if (WorldMapManager.Instance != null)
            WorldMapManager.Instance.OnZoneUnderSupplied -= HandleZoneUnderSupplied;
        if (SaveAndOfflineManager.Instance != null)
        {
            SaveAndOfflineManager.Instance.OnOfflineRewardsCalculated -= ShowOfflineRewardPopup;
            SaveAndOfflineManager.Instance.OnLoadCompleted -= TryHireStarterHeroes;
        }
    }

    void Update()
    {
        hudTimer += Time.unscaledDeltaTime;
        if (hudTimer < HUD_REFRESH_INTERVAL) return;
        hudTimer = 0f;
        RefreshHUD();
    }

    // ------------------------------------------------------------------ First launch

    private void TryHireStarterHeroes()
    {
        if (!autoHireStarterHeroes) return;
        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        if (tavern == null || tavern.hiredHeroes.Count > 0) return;

        HeroAgent tank = tavern.HireStarterHero(HeroJob.Bhayangkara, STARTER_ZONE_ID);
        HeroAgent ranger = tavern.HireStarterHero(HeroJob.Pemanah, STARTER_ZONE_ID);

        if (tank != null || ranger != null)
        {
            ShowToast("Two loyal warriors answer the call of Majapahit! Your squad is hunting in Alas Trik.");
            if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
        }
    }

    // ------------------------------------------------------------------ HUD refresh

    private void RefreshHUD()
    {
        RefreshTopResourceBar();
        RefreshCurrentZoneHUD();
    }

    private void RefreshTopResourceBar()
    {
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco == null) return;

        if (goldText != null && eco.guildTreasuryGold != lastGold)
        {
            lastGold = eco.guildTreasuryGold;
            goldText.text = NumberFormatter.FormatCompact(lastGold);
        }
        if (materialText != null && eco.monsterMaterials != lastMaterials)
        {
            lastMaterials = eco.monsterMaterials;
            materialText.text = NumberFormatter.FormatCompact(lastMaterials);
        }
        if (dustText != null && eco.enhancementDust != lastDust)
        {
            lastDust = eco.enhancementDust;
            dustText.text = NumberFormatter.FormatCompact(lastDust);
        }
        if (scrollText != null && eco.protectionScrolls != lastScrolls)
        {
            lastScrolls = eco.protectionScrolls;
            scrollText.text = lastScrolls.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        if (heroCapacityText != null && tavern != null)
        {
            int hired = tavern.hiredHeroes.Count;
            int cap = tavern.GetRosterCapacity();
            if (hired != lastHired || cap != lastCapacity)
            {
                lastHired = hired;
                lastCapacity = cap;
                heroCapacityText.text = $"{hired}/{cap}";
            }
        }
    }

    private void RefreshCurrentZoneHUD()
    {
        WorldMapManager world = WorldMapManager.Instance;
        if (world == null || world.currentViewedZone == null) return;
        MapZoneData zone = world.currentViewedZone;

        if (zone != lastZone)
        {
            lastZone = zone;
            lastSquadCP = int.MinValue;
            if (currentZoneNameText != null) currentZoneNameText.text = $"T{zone.mapTier} - {zone.zoneName}";
            if (zoneRecommendedCPText != null) zoneRecommendedCPText.text = $"Rec. CP: {NumberFormatter.FormatCompact(zone.recommendedCP)}";
            UIArt.Set(zoneThumbnailImage, MajapahitArtDatabase.Region(zone.mapTier));
            UIArt.Set(zoneHazardIconImage, MajapahitArtDatabase.Hazard(zone.hazard));
            UIArt.Set(bossPortraitImage, MajapahitArtDatabase.Boss(zone.mapTier));
            lastBossActive = !lastBossActive; // force portrait tint refresh below
        }

        float dropBonus, reduction;
        int effectiveCP = SquadSynergyCalculator.CalculateEffectiveSquadCP(zone.assignedHeroes, zone.hazard, out dropBonus, out reduction);
        if (currentSquadCPText != null && effectiveCP != lastSquadCP)
        {
            lastSquadCP = effectiveCP;
            currentSquadCPText.text = $"Squad CP: {NumberFormatter.FormatCompact(effectiveCP)}";
            currentSquadCPText.color = effectiveCP >= zone.recommendedCP ? Color.green
                : (effectiveCP >= zone.recommendedCP * 0.7f ? Color.yellow : new Color(1f, 0.35f, 0.35f));
        }

        RegionBossManager bosses = RegionBossManager.Instance;
        if (bosses == null) return;
        RegionBossData boss = bosses.GetBossForZone(zone.zoneId);
        if (boss == null) return;

        if (bossPortraitImage != null && boss.isBossSpawned != lastBossActive)
        {
            lastBossActive = boss.isBossSpawned;
            // Dimmed while the gauge fills, full colour during the raid.
            bossPortraitImage.color = lastBossActive ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }

        if (bossSummonProgressBar != null)
        {
            bossSummonProgressBar.value = boss.isBossSpawned
                ? boss.currentHP / Mathf.Max(1f, boss.maxHP)
                : (float)boss.currentZoneKills / Mathf.Max(1, boss.killsRequiredToSummon);
        }
        if (summonBossButton != null) summonBossButton.interactable = bosses.CanSummonBoss(zone.zoneId);
    }

    public void OnClickSummonCurrentZoneBoss()
    {
        WorldMapManager world = WorldMapManager.Instance;
        if (world == null || world.currentViewedZone == null || RegionBossManager.Instance == null) return;
        if (!RegionBossManager.Instance.SummonRegionBoss(world.currentViewedZone.zoneId))
            ShowToast("The Region Boss is not ready yet. Keep hunting to fill the summon gauge!");
    }

    // ------------------------------------------------------------------ Event handlers

    private void HandleItemCrafted(EquipmentItem item)
    {
        if (item.rarity >= ItemRarity.Epic) ShowToast($"[MASTERWORK] You forged {item.itemName}!");
    }

    private void HandleItemUpgraded(EquipmentItem item, bool success, string message) => ShowToast(message);
    private void HandleBossSpawned(RegionBossData boss) => ShowToast($"[BOSS RAID] {boss.bossName} has appeared!");

    private void HandleBossDefeated(RegionBossData boss, EquipmentBlueprint bp)
    {
        ShowToast(bp != null
            ? $"{boss.bossName} has been defeated! Blueprint unlocked: {bp.blueprintName}!"
            : $"{boss.bossName} has been defeated!");
    }

    private void HandleBossRaidFailed(RegionBossData boss) =>
        ShowToast($"[RAID FAILED] {boss.bossName} drove your squad back. Grow stronger and try again!");

    private void HandleBuildingUpgraded(TownBuildingData b) => ShowToast($"{b.buildingName} upgraded to Lv.{b.level}!");
    private void HandleViewedZoneChanged(MapZoneData zone) => RefreshHUD();
    private void HandlePurchaseFailed(string sku, string reason) => ShowToast(reason);

    private void HandleDecreeCompleted(DailyDecreeSaveData d) =>
        ShowToast($"Royal Decree complete: {RoyalDecreeQuestManager.GetDecreeTitle(d)}! Claim it in Decrees.");

    private void HandleAscensionUnlocked()
    {
        ShowToast("The Sumpah Palapa can now be sworn! Open Ascension to begin a new campaign.");
        RefreshCompactButtons();
    }

    private void HandleAscendedSeals(int seals) => RefreshCompactButtons();

    private void HandleZoneUnderSupplied(MapZoneData zone) =>
        ShowToast($"Expedition Rations ran out in {zone.zoneName}! Heroes fight at 85% until the treasury recovers.");

    /// <summary>Event-driven badges on the compact HUD buttons (no per-frame string building).</summary>
    private void RefreshCompactButtons()
    {
        RoyalDecreeQuestManager decrees = RoyalDecreeQuestManager.Instance;
        if (decreesButtonLabel != null && decrees != null)
        {
            int ready = decrees.CompletedCount - decrees.ClaimedCount + (decrees.CanClaimChest ? 1 : 0);
            decreesButtonLabel.text = ready > 0 ? $"Decrees ({ready}!)" : "Decrees";
        }

        SumpahPalapaPrestigeManager prestige = SumpahPalapaPrestigeManager.Instance;
        if (ascensionButtonLabel != null && prestige != null)
            ascensionButtonLabel.text = prestige.CanAscend ? "Ascension (Ready!)" : "Ascension";
    }

    // ------------------------------------------------------------------ Panels

    public void CloseAllPanels()
    {
        if (worldMapPanel) worldMapPanel.SetActive(false);
        if (tavernPanel) tavernPanel.SetActive(false);
        if (blacksmithPanel) blacksmithPanel.SetActive(false);
        if (townUpgradePanel) townUpgradePanel.SetActive(false);
        if (iapShopPanel) iapShopPanel.SetActive(false);
        if (royalDecreesPanel) royalDecreesPanel.SetActive(false);
        if (ascensionPanel) ascensionPanel.SetActive(false);
    }

    public void TogglePanel(GameObject targetPanel)
    {
        if (targetPanel == null) return;
        bool wasActive = targetPanel.activeSelf;
        CloseAllPanels();
        targetPanel.SetActive(!wasActive);
    }

    public void OpenWorldMapTab() => TogglePanel(worldMapPanel);
    public void OpenTavernTab() => TogglePanel(tavernPanel);
    public void OpenBlacksmithTab() => TogglePanel(blacksmithPanel);
    public void OpenTownUpgradeTab() => TogglePanel(townUpgradePanel);
    public void OpenIAPShopTab() => TogglePanel(iapShopPanel);
    public void OpenRoyalDecreesTab() => TogglePanel(royalDecreesPanel);
    public void OpenAscensionTab() => TogglePanel(ascensionPanel);

    // ------------------------------------------------------------------ Offline popup

    private void SetupOfflinePopupButtons()
    {
        if (claim1xButton != null)
        {
            claim1xButton.onClick.RemoveAllListeners();
            claim1xButton.onClick.AddListener(CloseOfflinePopup);
        }

        if (claim2xAdOrVipButton != null)
        {
            claim2xAdOrVipButton.onClick.RemoveAllListeners();
            claim2xAdOrVipButton.onClick.AddListener(() =>
            {
                MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
                if (iap == null) { CloseOfflinePopup(); return; }

                iap.RequestRewardedBonus(() =>
                {
                    OfflineRewardSummary reward = pendingOfflineReward;
                    if (reward != null && GuildEconomyManager.Instance != null)
                    {
                        GuildEconomyManager.Instance.guildTreasuryGold += reward.goldEarned;
                        GuildEconomyManager.Instance.monsterMaterials += reward.materialsEarned;
                        ShowToast("Offline rewards doubled!");
                    }
                    CloseOfflinePopup();
                },
                () => ShowToast("No reward video is available right now. Please try again later."));
            });
        }
    }

    private void CloseOfflinePopup()
    {
        pendingOfflineReward = null; // prevents claiming the 2x bonus twice
        if (offlineRewardPopup) offlineRewardPopup.SetActive(false);
    }

    private void ShowOfflineRewardPopup(OfflineRewardSummary summary)
    {
        pendingOfflineReward = summary;
        if (offlineRewardPopup == null) return;

        int minutes = Mathf.FloorToInt((float)summary.secondsOffline / 60f);
        if (offlineDurationText != null) offlineDurationText.text = $"Away Time: {minutes / 60}h {minutes % 60}m";
        if (offlineGoldText != null) offlineGoldText.text = $"+{NumberFormatter.FormatCompact(summary.goldEarned)} Gobog";
        if (offlineMaterialText != null) offlineMaterialText.text = $"+{NumberFormatter.FormatCompact(summary.materialsEarned)} Materials";
        offlineRewardPopup.SetActive(true);
    }

    // ------------------------------------------------------------------ Toast

    public void ShowToast(string message)
    {
        if (toastBannerObj == null || toastMessageText == null) return;
        toastMessageText.text = message;
        toastBannerObj.SetActive(true);
        if (toastCoroutine != null) StopCoroutine(toastCoroutine);
        toastCoroutine = StartCoroutine(HideToastAfterDelay());
    }

    private IEnumerator HideToastAfterDelay()
    {
        yield return ToastDelay;
        if (toastBannerObj != null) toastBannerObj.SetActive(false);
        toastCoroutine = null;
    }

    /// <summary>Kept for backward compatibility; use NumberFormatter.FormatCompact in new code.</summary>
    public static string FormatCompactNumber(long num) => NumberFormatter.FormatCompact(num);
}
