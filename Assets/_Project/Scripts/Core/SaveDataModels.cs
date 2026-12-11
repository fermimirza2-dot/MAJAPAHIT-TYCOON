using System;
using System.Collections.Generic;

[Serializable]
public class HeroSaveData
{
    public string heroName;
    public HeroJob job;
    public HeroGrade grade;
    public int level;
    public int experience;
    public int personalGold;
    public float baseAttack;
    public float currentHP;
    public float maxHP;
    public string assignedZoneId;
    public List<HeroTrait> traits = new List<HeroTrait>();
    public List<EquipmentItem> equippedItemsList = new List<EquipmentItem>();
}

[Serializable]
public class BuildingSaveData
{
    public TownBuildingType buildingType;
    public int level;
}

[Serializable]
public class BossProgressSaveData
{
    public string targetZoneId;
    public int currentZoneKills;
    public bool blueprintUnlocked;
}

[Serializable]
public class GameSaveData
{
    public int saveVersion = CURRENT_VERSION;
    public const int CURRENT_VERSION = 4;
    public string lastSaveTimestampUtc;
    public long guildTreasuryGold;
    public int enhancementDust;
    public int monsterMaterials;
    public int protectionScrolls;
    public ItemRarity autoSalvageThreshold;
    public PlayerIAPEntitlements iapEntitlements;

    public List<HeroSaveData> heroes = new List<HeroSaveData>();
    public List<EquipmentItem> shopRackItems = new List<EquipmentItem>();
    public List<BuildingSaveData> buildings = new List<BuildingSaveData>();
    public List<BossProgressSaveData> bossProgress = new List<BossProgressSaveData>();

    // v4 (Phase 6). Older files lack these fields; JsonUtility keeps the initializer defaults below.
    public PrestigeSaveData prestige = new PrestigeSaveData();
    public DecreeSaveData decrees = new DecreeSaveData();
    public TutorialSaveData tutorial = new TutorialSaveData();
    /// <summary>UTC day (yyyyMMdd) of the last daily reset. 0 = never (forces a fresh roll on first load).</summary>
    public int lastDailyResetUtcDay;
}

[Serializable]
public class PrestigeSaveData
{
    public int suryaSeals;
    public int totalAscensions;
    public int lifetimeHighestBossTier;
    public long runTaxEarned;
    public int runHighestBossTier;
    public List<int> nodeRanks = new List<int> { 0, 0, 0, 0 };
}

[Serializable]
public class DailyDecreeSaveData
{
    public DecreeType type;
    public int target;
    public int progress;
    public bool claimed;
    public int rewardGold;
    public int rewardDust;
    public int rewardCharms;
}

[Serializable]
public class DecreeSaveData
{
    public List<DailyDecreeSaveData> active = new List<DailyDecreeSaveData>();
    public bool chestClaimed;
    public int merchantWindow = -1;
    public List<bool> merchantPurchased = new List<bool> { false, false, false };
    public bool merchantAdUsed;
}

[Serializable]
public class TutorialSaveData
{
    public bool isTutorialCompleted;
    public int currentStep; // 0..4 while active
}

[Serializable]
public class OfflineRewardSummary
{
    public double secondsOffline;
    public long goldEarned;
    public int materialsEarned;
    public int dustEarned;
    public int expEarnedPerHero;
    public long rationsPaid;
    public bool rationsShort;
    public List<EquipmentItem> rareItemsFound = new List<EquipmentItem>();
}
