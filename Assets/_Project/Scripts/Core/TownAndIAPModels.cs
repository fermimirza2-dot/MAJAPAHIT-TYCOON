using System;

public enum TownBuildingType
{
    Tavern,         // Grand Pendopo
    Blacksmith,     // Besalen Empu
    Clinic,         // Balai Usada
    Market          // Pasar Bubat
}

[Serializable]
public class TownBuildingData
{
    public TownBuildingType buildingType;
    public string buildingName;
    public int level = 1;
    public int maxLevel = 20;
    public long baseUpgradeCost = 250;
    public int baseMaterialCost = 10;

    public long GetNextUpgradeGoldCost() => (long)(baseUpgradeCost * Math.Pow(1.65, level - 1));
    public int GetNextUpgradeMatCost() => (int)(baseMaterialCost * Math.Pow(1.35, level - 1));
}

[Serializable]
public class PlayerIAPEntitlements
{
    public bool hasNoAds = false;
    public bool hasVipPass = false;
    public bool hasAutoForge = false;
    public bool hasAutoBossSummon = false;
}
