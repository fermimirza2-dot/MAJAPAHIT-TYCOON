using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using System.Text;

public class BlacksmithUIController : MonoBehaviour
{
    public GameObject forgeSectionObj;
    public GameObject enhanceSectionObj;
    public Button switchToForgeTabBtn;
    public Button switchToEnhanceTabBtn;

    public TMP_Dropdown slotDropdown;
    public TMP_Dropdown tierDropdown;
    public TMP_Text craftCostText;
    public Button craftSingleButton;
    public TMP_Dropdown autoForgeTargetRarityDropdown;
    public Button autoForgeButton;
    public TMP_Text lastCraftedResultText;

    public TMP_Dropdown heroSelectDropdown;
    public Button selectWeaponSlotBtn;
    public Button selectArmorSlotBtn;
    public Button selectAccessorySlotBtn;
    public TMP_Text selectedEquipDetailText;
    public Image selectedEquipIcon;
    [Tooltip("Rarity frame drawn around the equipment icon (Phase 8 art).")]
    public Image selectedEquipFrame;
    [Tooltip("Besalen forge sparks played over the anvil on a successful forge / enhance / reforge.")]
    public UIVfxPop forgeVfx;
    public TMP_Text upgradeStatsAndCostText;
    public Toggle useProtectionScrollToggle;
    public Button upgradeEquipButton;

    [Header("Pamor Reforging (sub-stat reroll)")]
    public TMP_Dropdown rerollLockDropdown;
    public TMP_Text rerollCostText;
    public Button rerollButton;

    /// <summary>Auto-Forge targets start at Rare (index 0 = Rare, 1 = Epic, 2 = Legendary).</summary>
    private const int AUTO_FORGE_RARITY_OFFSET = (int)ItemRarity.Rare;

    private HeroAgent selectedHero;
    private EquipSlot selectedEnhanceSlot = EquipSlot.Weapon;
    private MonetizationAndIAPManager subscribedIap;
    private BlacksmithManager subscribedSmith;

    void OnEnable()
    {
        SetupNavigationButtons();
        InitializeDropdowns();
        PopulateHeroDropdown();
        RefreshCraftCostPreview();
        RefreshEnhancePreview();

        subscribedIap = MonetizationAndIAPManager.Instance;
        if (subscribedIap != null) subscribedIap.OnAutoForgeCompleted += HandleAutoForgeFinished;

        subscribedSmith = BlacksmithManager.Instance;
        if (subscribedSmith != null)
        {
            subscribedSmith.OnCraftFailed += HandleCraftFailed;
            subscribedSmith.OnSubStatsRerolled += HandleSubStatsRerolled;
        }
    }

    void OnDisable()
    {
        if (subscribedIap != null) subscribedIap.OnAutoForgeCompleted -= HandleAutoForgeFinished;
        if (subscribedSmith != null)
        {
            subscribedSmith.OnCraftFailed -= HandleCraftFailed;
            subscribedSmith.OnSubStatsRerolled -= HandleSubStatsRerolled;
        }
        subscribedIap = null;
        subscribedSmith = null;
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void SetupNavigationButtons()
    {
        Bind(switchToForgeTabBtn, () => ShowSection(true));
        Bind(switchToEnhanceTabBtn, () => ShowSection(false));
        Bind(craftSingleButton, OnClickCraftSingle);
        Bind(autoForgeButton, OnClickStartAutoForge);
        Bind(selectWeaponSlotBtn, () => SelectEnhanceSlot(EquipSlot.Weapon));
        Bind(selectArmorSlotBtn, () => SelectEnhanceSlot(EquipSlot.Armor));
        Bind(selectAccessorySlotBtn, () => SelectEnhanceSlot(EquipSlot.Accessory));
        Bind(upgradeEquipButton, OnClickUpgradeSelectedEquipment);
        Bind(rerollButton, OnClickReroll);

        if (rerollLockDropdown != null)
        {
            rerollLockDropdown.onValueChanged.RemoveAllListeners();
            rerollLockDropdown.onValueChanged.AddListener(_ => RefreshRerollCost());
        }

        if (useProtectionScrollToggle != null)
        {
            useProtectionScrollToggle.onValueChanged.RemoveAllListeners();
            useProtectionScrollToggle.onValueChanged.AddListener(_ => RefreshEnhancePreview());
        }
    }

    private void ShowSection(bool forge)
    {
        if (forgeSectionObj != null) forgeSectionObj.SetActive(forge);
        if (enhanceSectionObj != null) enhanceSectionObj.SetActive(!forge);
        if (forge) RefreshCraftCostPreview();
        else { PopulateHeroDropdown(); RefreshEnhancePreview(); }
    }

    private void SelectEnhanceSlot(EquipSlot slot)
    {
        selectedEnhanceSlot = slot;
        RefreshEnhancePreview();
    }

    private void InitializeDropdowns()
    {
        if (slotDropdown != null)
        {
            slotDropdown.ClearOptions();
            slotDropdown.AddOptions(new List<string>(Enum.GetNames(typeof(EquipSlot))));
        }

        if (tierDropdown != null)
        {
            tierDropdown.ClearOptions();
            int maxTier = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetMaxCraftableTier() : 1;
            List<string> tierOptions = new List<string>();
            for (int t = 1; t <= maxTier; t++) tierOptions.Add($"Tier {t}");
            tierDropdown.AddOptions(tierOptions);
            tierDropdown.onValueChanged.RemoveAllListeners();
            tierDropdown.onValueChanged.AddListener(_ => RefreshCraftCostPreview());
        }

        if (autoForgeTargetRarityDropdown != null)
        {
            autoForgeTargetRarityDropdown.ClearOptions();
            List<string> rarityOptions = new List<string>();
            for (int r = AUTO_FORGE_RARITY_OFFSET; r <= (int)ItemRarity.Legendary; r++) rarityOptions.Add($"Stop at {(ItemRarity)r}+");
            autoForgeTargetRarityDropdown.AddOptions(rarityOptions);
        }
    }

    private int SelectedTier => tierDropdown != null ? tierDropdown.value + 1 : 1;
    private EquipSlot SelectedCraftSlot => slotDropdown != null ? (EquipSlot)slotDropdown.value : EquipSlot.Weapon;

    private void RefreshCraftCostPreview()
    {
        if (BlacksmithManager.Instance == null || craftCostText == null) return;
        int tier = SelectedTier;
        craftCostText.text = $"Cost: {NumberFormatter.FormatCompact(BlacksmithManager.Instance.GetForgeGoldPrice(tier))} Gobog  |  {BlacksmithManager.Instance.GetForgeMaterialPrice(tier)} Materials";
    }

    private void OnClickCraftSingle()
    {
        if (BlacksmithManager.Instance == null) return;
        float rarityMult = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetBlacksmithRarityMultiplier() : 1.0f;

        EquipmentItem forged = BlacksmithManager.Instance.CraftEquipment(SelectedCraftSlot, SelectedTier, rarityMult);
        if (forged == null) return; // OnCraftFailed shows the reason

        if (TownShopManager.Instance != null) TownShopManager.Instance.ListItemInShop(forged);
        PlayForgeVfx();
        if (lastCraftedResultText != null)
            lastCraftedResultText.text = $"Forged: <b>[{forged.rarity}] {forged.itemName}</b> (Power: {NumberFormatter.FormatCompact((long)forged.GetTotalPower())}) - now on display at Pasar Bubat!";
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private void HandleCraftFailed(string reason) => Toast(reason);

    private void OnClickStartAutoForge()
    {
        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (iap == null || !iap.entitlements.hasAutoForge)
        {
            Toast("Auto-Forge is locked! Unlock it in the Royal Shop.");
            return;
        }
        if (iap.IsAutoForging) return;

        int rarityIndex = autoForgeTargetRarityDropdown != null ? autoForgeTargetRarityDropdown.value : 0;
        if (lastCraftedResultText != null) lastCraftedResultText.text = "Auto-Forging...";
        iap.StartAutoForge(SelectedCraftSlot, SelectedTier, (ItemRarity)(rarityIndex + AUTO_FORGE_RARITY_OFFSET));
    }

    private void HandleAutoForgeFinished(EquipmentItem finalItem, int attempts)
    {
        if (lastCraftedResultText != null)
        {
            lastCraftedResultText.text = finalItem != null
                ? $"Auto-Forge finished ({attempts} attempts): <b>[{finalItem.rarity}] {finalItem.itemName}</b>!"
                : $"Auto-Forge stopped after {attempts} attempts: out of resources.";
        }
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private void PopulateHeroDropdown()
    {
        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        if (heroSelectDropdown == null) return;

        heroSelectDropdown.onValueChanged.RemoveAllListeners();
        heroSelectDropdown.ClearOptions();
        if (tavern == null || tavern.hiredHeroes.Count == 0) { selectedHero = null; return; }

        List<string> heroNames = new List<string>(tavern.hiredHeroes.Count);
        foreach (var h in tavern.hiredHeroes) heroNames.Add($"{h.heroName} ({h.job})");
        heroSelectDropdown.AddOptions(heroNames);

        int keep = selectedHero != null ? tavern.hiredHeroes.IndexOf(selectedHero) : -1;
        if (keep < 0) keep = 0;
        heroSelectDropdown.value = keep;
        selectedHero = tavern.hiredHeroes[keep];

        heroSelectDropdown.onValueChanged.AddListener(idx =>
        {
            if (idx >= 0 && idx < tavern.hiredHeroes.Count) selectedHero = tavern.hiredHeroes[idx];
            RefreshEnhancePreview();
        });
    }

    private void RefreshEnhancePreview()
    {
        if (selectedEquipDetailText == null || upgradeStatsAndCostText == null || upgradeEquipButton == null) return;

        EquipmentItem item = selectedHero != null ? selectedHero.GetEquipped(selectedEnhanceSlot) : null;
        if (item != null) UIArt.Set(selectedEquipIcon, MajapahitArtDatabase.Equipment(item), Color.white);
        else UIArt.Set(selectedEquipIcon, null);
        UIArt.Set(selectedEquipFrame, item != null ? MajapahitArtDatabase.ItemFrame(item.rarity) : null, false);
        if (item == null || BlacksmithManager.Instance == null)
        {
            selectedEquipDetailText.text = selectedHero == null ? "Hire a hero at the Pendopo first." : $"This hero has no {selectedEnhanceSlot} equipped.";
            upgradeStatsAndCostText.text = "-";
            upgradeEquipButton.interactable = false;
            RefreshRerollSection(null);
            return;
        }

        RefreshRerollSection(item);

        string passiveLine = item.passive != EquipmentPassive.None
            ? $"\n<color=#FFD24D>{PassiveLibrary.GetDisplayText(item.passive)}</color>"
            : "";
        selectedEquipDetailText.text = $"<b>[{item.rarity}] {item.itemName} (+{item.upgradeLevel})</b>\nTotal Power: {NumberFormatter.FormatCompact((long)item.GetTotalPower())}{passiveLine}";

        if (item.upgradeLevel >= EquipmentItem.MAX_UPGRADE_LEVEL)
        {
            upgradeStatsAndCostText.text = "MAX LEVEL (+15 REACHED)";
            upgradeEquipButton.interactable = false;
            return;
        }

        BlacksmithManager smith = BlacksmithManager.Instance;
        string rate = NumberFormatter.FormatPercent(smith.GetUpgradeSuccessRate(item.upgradeLevel));
        string riskNote = "";
        if (BlacksmithManager.IsProtectionRelevant(item))
        {
            bool charmOn = useProtectionScrollToggle != null && useProtectionScrollToggle.isOn;
            riskNote = charmOn
                ? " <color=#66FF99>(Protected by a Rajah Charm)</color>"
                : " <color=#FF6666>(Drops -1 on failure without a Rajah Charm!)</color>";
        }

        upgradeStatsAndCostText.text = $"Success Rate: <b>{rate}</b>{riskNote}\nCost: {smith.GetUpgradeDustCost(item)} Pamor Dust  |  {NumberFormatter.FormatCompact(smith.GetUpgradeGoldCost(item))} Gobog";
        upgradeEquipButton.interactable = true;
    }

    private void OnClickUpgradeSelectedEquipment()
    {
        if (selectedHero == null || BlacksmithManager.Instance == null) return;
        EquipmentItem item = selectedHero.GetEquipped(selectedEnhanceSlot);
        if (item == null) return;

        int levelBefore = item.upgradeLevel;
        BlacksmithManager.Instance.TryUpgradeEquipment(item, useProtectionScrollToggle != null && useProtectionScrollToggle.isOn);
        if (item.upgradeLevel > levelBefore) PlayForgeVfx();
        RefreshEnhancePreview();
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private void PlayForgeVfx()
    {
        if (forgeVfx != null) forgeVfx.Play(SkillVfx.BesalenForgeSparks);
    }

    private static void Toast(string message)
    {
        if (GameHUDController.Instance != null) GameHUDController.Instance.ShowToast(message);
    }

    // ------------------------------------------------------------------ Pamor Reforging

    private EquipmentItem rerollItem;
    private int rerollOptionsVersion = -1;

    private void RefreshRerollSection(EquipmentItem item)
    {
        rerollItem = item;
        bool canReforge = item != null && item.subStats != null && item.subStats.Count > 0;

        if (rerollLockDropdown != null)
        {
            // Rebuild options only when the item or its stats changed.
            int version = item == null ? -1 : item.GetHashCode() ^ (item.statVersion * 397) ^ item.rerollCount;
            if (version != rerollOptionsVersion)
            {
                rerollOptionsVersion = version;
                rerollLockDropdown.onValueChanged.RemoveAllListeners();
                rerollLockDropdown.ClearOptions();
                List<string> options = new List<string> { "No Lock" };
                if (canReforge)
                {
                    for (int i = 0; i < item.subStats.Count; i++)
                        options.Add($"Lock {item.subStats[i].statName} {item.subStats[i].value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} (x2 cost)");
                }
                rerollLockDropdown.AddOptions(options);
                rerollLockDropdown.value = 0;
                rerollLockDropdown.onValueChanged.AddListener(_ => RefreshRerollCost());
            }
            rerollLockDropdown.interactable = canReforge && item.subStats.Count > 1;
        }

        RefreshRerollCost();
    }

    private int SelectedLockIndex => rerollLockDropdown != null ? rerollLockDropdown.value - 1 : -1;

    private void RefreshRerollCost()
    {
        EquipmentItem item = rerollItem;
        bool canReforge = item != null && item.subStats != null && item.subStats.Count > 0;
        if (rerollButton != null) rerollButton.interactable = canReforge;
        if (rerollCostText == null) return;

        if (!canReforge)
        {
            rerollCostText.text = "Pamor Reforging: needs an Uncommon or rarer item with sub-stats.";
            return;
        }

        bool locked = SelectedLockIndex >= 0;
        StringBuilder sb = new StringBuilder(128);
        sb.Append("Sub-Stats: ");
        for (int i = 0; i < item.subStats.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(item.subStats[i].statName).Append(' ').Append(item.subStats[i].value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        }
        sb.Append("\nReforge Cost: ").Append(NumberFormatter.FormatCompact(item.GetRerollGoldCost(locked))).Append(" Gobog  |  ")
          .Append(NumberFormatter.FormatCompact(item.GetRerollDustCost(locked))).Append(" Pamor Dust");
        rerollCostText.text = sb.ToString();
    }

    private void OnClickReroll()
    {
        if (rerollItem == null || BlacksmithManager.Instance == null) return;
        BlacksmithManager.Instance.TryRerollSubStats(rerollItem, SelectedLockIndex);
    }

    private void HandleSubStatsRerolled(EquipmentItem item, bool success, string message)
    {
        Toast(message);
        if (success)
        {
            PlayForgeVfx();
            RefreshEnhancePreview();
            if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
        }
    }
}
