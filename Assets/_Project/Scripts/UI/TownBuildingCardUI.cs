using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class TownBuildingCardUI : MonoBehaviour
{
    public TMP_Text buildingNameAndLevelText;
    public TMP_Text currentBonusEffectText;
    public TMP_Text upgradeCostText;
    public Button upgradeButton;
    public TMP_Text upgradeButtonLabel;
    public Image buildingImage;

    private TownBuildingData buildingData;
    private Action<TownBuildingType> onUpgradeCallback;

    public void Setup(TownBuildingData data, Action<TownBuildingType> upgradeCallback)
    {
        buildingData = data;
        onUpgradeCallback = upgradeCallback;

        UIArt.Set(buildingImage, MajapahitArtDatabase.Building(data.buildingType));
        if (buildingNameAndLevelText != null)
            buildingNameAndLevelText.text = $"{data.buildingName}  <color=#FFD700>(Lv.{data.level}/{data.maxLevel})</color>";
        if (currentBonusEffectText != null) currentBonusEffectText.text = GetBuildingEffectDescription(data);

        bool isMaxed = data.level >= data.maxLevel;
        if (isMaxed)
        {
            if (upgradeCostText != null) upgradeCostText.text = "MAXIMUM LEVEL";
            if (upgradeButtonLabel != null) upgradeButtonLabel.text = "MAXED";
        }
        else
        {
            if (upgradeCostText != null)
                upgradeCostText.text = $"Upgrade Cost: {NumberFormatter.FormatCompact(data.GetNextUpgradeGoldCost())} Gobog  |  {data.GetNextUpgradeMatCost()} Materials";
            if (upgradeButtonLabel != null) upgradeButtonLabel.text = "Upgrade";
        }

        if (upgradeButton != null)
        {
            upgradeButton.interactable = !isMaxed && TownUpgradeManager.Instance != null && TownUpgradeManager.Instance.CanAffordUpgrade(data);
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(() => onUpgradeCallback?.Invoke(buildingData.buildingType));
        }
    }

    private static string GetNextJobUnlockHint(int pendopoLevel)
    {
        int bestLevel = int.MaxValue;
        HeroJob? next = null;
        foreach (HeroJob job in (HeroJob[])Enum.GetValues(typeof(HeroJob)))
        {
            int unlock = TavernRecruitmentManager.GetJobUnlockPendopoLevel(job);
            if (unlock > pendopoLevel && unlock < bestLevel) { bestLevel = unlock; next = job; }
        }
        return next.HasValue ? $"Next Job: {next.Value} at Lv.{bestLevel}" : "All 10 Jobs unlocked";
    }

    private static string GetBuildingEffectDescription(TownBuildingData data)
    {
        TownUpgradeManager town = TownUpgradeManager.Instance;
        if (town == null) return "";

        switch (data.buildingType)
        {
            case TownBuildingType.Tavern:
                return $"Hero Capacity: <b>{town.GetMaxHeroRosterCapacity()}</b>  |  {GetNextJobUnlockHint(data.level)}";
            case TownBuildingType.Blacksmith:
                return $"Max Forge Tier: <b>T{town.GetMaxCraftableTier()}</b>  |  Rarity Bonus: <b>+{NumberFormatter.FormatPercent(town.GetBlacksmithRarityMultiplier() - 1f)}</b>";
            case TownBuildingType.Clinic:
                return $"Jamu & Healing Income: <b>+{NumberFormatter.FormatPercent(town.GetClinicIncomeMultiplier() - 1f)}</b>";
            case TownBuildingType.Market:
                return $"Guild Tax & Equipment Sales Bonus: <b>+{NumberFormatter.FormatPercent(town.GetMarketTaxBonus())}</b>";
            default:
                return "";
        }
    }
}
