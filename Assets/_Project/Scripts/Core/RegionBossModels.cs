using System;

[Serializable]
public class EquipmentBlueprint
{
    public string blueprintId;
    public string blueprintName;
    public EquipSlot slot;
    public int tier;
    public ItemRarity guaranteedMinRarity;
    public EquipmentPassive passive = EquipmentPassive.None;
    public string specialPassiveName;
    public string specialPassiveDesc;
    public bool isUnlocked;
}

[Serializable]
public class RegionBossData
{
    public string bossName;
    public string targetZoneId;
    public float maxHP;
    public float currentHP;
    public float baseAttack;
    public int recommendedBossCP;

    public int killsRequiredToSummon = 50;
    public int currentZoneKills = 0;
    public bool isBossSpawned = false;
    public bool isEnraged = false;

    public EquipmentBlueprint dropBlueprint;
}
