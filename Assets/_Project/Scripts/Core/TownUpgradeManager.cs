using UnityEngine;
using System;
using System.Collections.Generic;

public class TownUpgradeManager : MonoBehaviour
{
    public static TownUpgradeManager Instance;

    public event Action<TownBuildingData> OnBuildingUpgraded;

    public List<TownBuildingData> buildings = new List<TownBuildingData>
    {
        new TownBuildingData { buildingType = TownBuildingType.Tavern, buildingName = "Grand Pendopo (Tavern)", level = 1, baseUpgradeCost = 300, baseMaterialCost = 10 },
        new TownBuildingData { buildingType = TownBuildingType.Blacksmith, buildingName = "Besalen Empu (Blacksmith)", level = 1, baseUpgradeCost = 400, baseMaterialCost = 15 },
        new TownBuildingData { buildingType = TownBuildingType.Clinic, buildingName = "Balai Usada (Clinic)", level = 1, baseUpgradeCost = 250, baseMaterialCost = 8 },
        new TownBuildingData { buildingType = TownBuildingType.Market, buildingName = "Pasar Bubat (Market)", level = 1, baseUpgradeCost = 350, baseMaterialCost = 12 }
    };

    void Awake() => Instance = this;

    public TownBuildingData GetBuilding(TownBuildingType type) => buildings.Find(b => b.buildingType == type);
    public int GetBuildingLevel(TownBuildingType type)
    {
        TownBuildingData b = GetBuilding(type);
        return b != null ? b.level : 1;
    }

    public bool CanAffordUpgrade(TownBuildingData b)
    {
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        return b != null && eco != null && b.level < b.maxLevel &&
               eco.guildTreasuryGold >= b.GetNextUpgradeGoldCost() &&
               eco.monsterMaterials >= b.GetNextUpgradeMatCost();
    }

    public bool TryUpgradeBuilding(TownBuildingType type)
    {
        TownBuildingData b = GetBuilding(type);
        if (!CanAffordUpgrade(b)) return false;

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        eco.guildTreasuryGold -= b.GetNextUpgradeGoldCost();
        eco.monsterMaterials -= b.GetNextUpgradeMatCost();
        b.level++;

        OnBuildingUpgraded?.Invoke(b);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
        return true;
    }

    public void SetBuildingLevel(TownBuildingType type, int level)
    {
        TownBuildingData b = GetBuilding(type);
        if (b != null) b.level = Mathf.Clamp(level, 1, b.maxLevel);
    }

    public int GetMaxHeroRosterCapacity() => 4 + ((GetBuildingLevel(TownBuildingType.Tavern) - 1) * 2);
    public float GetBlacksmithRarityMultiplier() => 1.0f + ((GetBuildingLevel(TownBuildingType.Blacksmith) - 1) * 0.05f);
    public int GetMaxCraftableTier() => Mathf.Min(10, 1 + (GetBuildingLevel(TownBuildingType.Blacksmith) / 2));
    public float GetClinicIncomeMultiplier() => 1.0f + ((GetBuildingLevel(TownBuildingType.Clinic) - 1) * 0.10f);
    public float GetMarketTaxBonus() => (GetBuildingLevel(TownBuildingType.Market) - 1) * 0.03f;
}
