using UnityEngine;
using System;

public class BlacksmithManager : MonoBehaviour
{
    public const int MAX_UPGRADE_LEVEL = EquipmentItem.MAX_UPGRADE_LEVEL;
    /// <summary>From this level a failed enhancement drops the item by -1 unless a Rajah Charm is used.</summary>
    public const int PROTECTION_REQUIRED_LEVEL = 7;

    public static BlacksmithManager Instance;

    public event Action<EquipmentItem> OnItemCrafted;
    public event Action<string> OnCraftFailed;
    public event Action<EquipmentItem, bool, string> OnItemUpgraded;
    /// <summary>Raised only for real enhancement attempts (resources were spent). bool = success.</summary>
    public event Action<EquipmentItem, bool> OnUpgradeAttempted;
    /// <summary>Pamor Reforging result: item, success, English message.</summary>
    public event Action<EquipmentItem, bool, string> OnSubStatsRerolled;

    void Awake() => Instance = this;

    public int GetCraftGoldCost(int tier) => Mathf.RoundToInt(100 * Mathf.Pow(1.5f, tier - 1));
    public int GetCraftMaterialCost(int tier) => 5 * tier;

    /// <summary>What the guild actually pays at the anvil (Empu Mastery discount). Pasar Bubat prices keep using the base cost.</summary>
    public long GetForgeGoldPrice(int tier) => (long)Mathf.Round(GetCraftGoldCost(tier) * SumpahPalapaPrestigeManager.ForgeCostMultiplier);
    public int GetForgeMaterialPrice(int tier) => Mathf.Max(1, Mathf.RoundToInt(GetCraftMaterialCost(tier) * SumpahPalapaPrestigeManager.ForgeCostMultiplier));

    private int GetMaxCraftableTier() => TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetMaxCraftableTier() : 10;

    private bool TrySpend(long gold, int materials)
    {
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco == null || eco.guildTreasuryGold < gold || eco.monsterMaterials < materials) return false;
        eco.guildTreasuryGold -= gold;
        eco.monsterMaterials -= materials;
        return true;
    }

    public EquipmentItem CraftEquipment(EquipSlot slot, int tier, float rarityBoostMultiplier = 1.0f)
    {
        if (tier < 1 || tier > GetMaxCraftableTier())
        {
            OnCraftFailed?.Invoke($"Upgrade Besalen Empu to forge Tier {tier} equipment.");
            return null;
        }

        if (!TrySpend(GetForgeGoldPrice(tier), GetForgeMaterialPrice(tier)))
        {
            OnCraftFailed?.Invoke("Not enough Gobog or Monster Materials!");
            return null;
        }

        ItemRarity rolledRarity = RollCraftRarity(rarityBoostMultiplier * SumpahPalapaPrestigeManager.ForgeRarityMultiplier);

        EquipmentItem newItem = new EquipmentItem
        {
            itemId = Guid.NewGuid().ToString(),
            tier = tier,
            rarity = rolledRarity,
            slot = slot,
            upgradeLevel = 0,
            baseMainStat = 28f * Mathf.Pow(1.55f, tier - 1)
        };
        newItem.itemName = $"Forged {rolledRarity} T{tier} {slot}";

        int subStatCount = (int)rolledRarity;
        for (int i = 0; i < subStatCount; i++)
        {
            string chosenStat = SubStatNames.Pool[UnityEngine.Random.Range(0, SubStatNames.Pool.Length)];
            newItem.subStats.Add(new SubStat { statName = chosenStat, value = EconomyBalanceExtensions.RollForgedSubStatValue(rolledRarity) });
        }

        if (rolledRarity == ItemRarity.Legendary)
        {
            newItem.passive = EquipmentPassive.GrandPamor;
            newItem.uniquePassive = PassiveLibrary.GetDisplayText(newItem.passive);
        }

        OnItemCrafted?.Invoke(newItem);
        return newItem;
    }

    public EquipmentItem CraftFromBlueprint(EquipmentBlueprint bp)
    {
        if (bp == null || !bp.isUnlocked) return null;

        if (!TrySpend(GetForgeGoldPrice(bp.tier) * 2L, GetForgeMaterialPrice(bp.tier) * 2))
        {
            OnCraftFailed?.Invoke("Not enough Gobog or Monster Materials for this Blueprint!");
            return null;
        }

        // Blueprints populated by older builds only carry the passive name: resolve it once and store it.
        if (bp.passive == EquipmentPassive.None) bp.passive = PassiveLibrary.ResolveFromText(bp.specialPassiveName);

        ItemRarity rolledRarity = RollCraftRarity(1.5f * SumpahPalapaPrestigeManager.ForgeRarityMultiplier);
        if (rolledRarity < bp.guaranteedMinRarity) rolledRarity = bp.guaranteedMinRarity;

        EquipmentItem specialItem = new EquipmentItem
        {
            itemId = Guid.NewGuid().ToString(),
            itemName = $"{bp.blueprintName} ({rolledRarity})",
            tier = bp.tier,
            rarity = rolledRarity,
            slot = bp.slot,
            upgradeLevel = 0,
            baseMainStat = 35f * Mathf.Pow(1.55f, bp.tier - 1),
            passive = bp.passive,
            uniquePassive = bp.passive != EquipmentPassive.None
                ? PassiveLibrary.GetDisplayText(bp.passive)
                : $"{bp.specialPassiveName}: {bp.specialPassiveDesc}"
        };

        OnItemCrafted?.Invoke(specialItem);
        return specialItem;
    }

    private ItemRarity RollCraftRarity(float boostMult)
    {
        float roll = UnityEngine.Random.Range(0f, 100f);
        float legChance = 1.5f * boostMult;
        float epicChance = 8.5f * boostMult;
        float rareChance = 25.0f * boostMult;
        float uncommonChance = 40.0f;

        if (roll < legChance) return ItemRarity.Legendary;
        if (roll < legChance + epicChance) return ItemRarity.Epic;
        if (roll < legChance + epicChance + rareChance) return ItemRarity.Rare;
        if (roll < legChance + epicChance + rareChance + uncommonChance) return ItemRarity.Uncommon;
        return ItemRarity.Common;
    }

    public int GetUpgradeDustCost(EquipmentItem item) => Mathf.RoundToInt((10 * item.tier) * Mathf.Pow(1.35f, item.upgradeLevel));
    public int GetUpgradeGoldCost(EquipmentItem item) => Mathf.RoundToInt((50 * item.tier) * Mathf.Pow(1.4f, item.upgradeLevel));

    public float GetUpgradeSuccessRate(int currentLevel)
    {
        if (currentLevel < 4) return 1.0f;
        if (currentLevel < 7) return 0.80f - ((currentLevel - 4) * 0.10f);
        if (currentLevel < 11) return 0.45f - ((currentLevel - 7) * 0.05f);
        return Mathf.Max(0.10f, 0.25f - ((currentLevel - 11) * 0.04f));
    }

    public static bool IsProtectionRelevant(EquipmentItem item) => item != null && item.upgradeLevel >= PROTECTION_REQUIRED_LEVEL;

    public bool TryUpgradeEquipment(EquipmentItem item, bool useProtectionScroll)
    {
        if (item == null || item.upgradeLevel >= MAX_UPGRADE_LEVEL) return false;

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        if (eco == null) return false;

        int dustCost = GetUpgradeDustCost(item);
        int goldCost = GetUpgradeGoldCost(item);
        // A Rajah Charm is only consumed where it actually protects something (+7 and above).
        bool consumeCharm = useProtectionScroll && IsProtectionRelevant(item);

        if (eco.enhancementDust < dustCost || eco.guildTreasuryGold < goldCost)
        {
            OnItemUpgraded?.Invoke(item, false, "Not enough Pamor Dust or Gobog!");
            return false;
        }

        if (consumeCharm && eco.protectionScrolls <= 0)
        {
            OnItemUpgraded?.Invoke(item, false, "You are out of Rajah Charms!");
            return false;
        }

        eco.enhancementDust -= dustCost;
        eco.guildTreasuryGold -= goldCost;
        if (consumeCharm) eco.protectionScrolls--;

        bool isSuccess = UnityEngine.Random.value <= GetUpgradeSuccessRate(item.upgradeLevel);
        OnUpgradeAttempted?.Invoke(item, isSuccess);

        if (isSuccess)
        {
            item.upgradeLevel++;
            OnItemUpgraded?.Invoke(item, true, $"Success! {item.itemName} is now +{item.upgradeLevel}!");
            return true;
        }

        if (IsProtectionRelevant(item) && !consumeCharm)
        {
            item.upgradeLevel--;
            OnItemUpgraded?.Invoke(item, false, $"Failed! The tempering cracked and dropped to +{item.upgradeLevel}.");
        }
        else if (consumeCharm)
        {
            OnItemUpgraded?.Invoke(item, false, $"Failed, but the Rajah Charm kept it safe at +{item.upgradeLevel}!");
        }
        else
        {
            OnItemUpgraded?.Invoke(item, false, $"Failed! The item stays at +{item.upgradeLevel}.");
        }
        return false;
    }

    // ------------------------------------------------------------------ Pamor Reforging (late-game sink)

    /// <summary>
    /// Re-rolls every sub-stat of the item (same count, same rarity value range). Optionally keeps one sub-stat
    /// (<paramref name="lockedStatIndex"/>) at double cost. Each reforge of the same item costs 25% more than the last.
    /// </summary>
    public bool TryRerollSubStats(EquipmentItem item, int lockedStatIndex = -1)
    {
        if (item == null || item.subStats == null || item.subStats.Count == 0)
        {
            OnSubStatsRerolled?.Invoke(item, false, "Only Uncommon or rarer items have sub-stats to reforge.");
            return false;
        }

        bool withLock = lockedStatIndex >= 0;
        if (withLock && lockedStatIndex >= item.subStats.Count)
        {
            OnSubStatsRerolled?.Invoke(item, false, "That sub-stat slot doesn't exist on this item.");
            return false;
        }
        if (withLock && item.subStats.Count == 1)
        {
            OnSubStatsRerolled?.Invoke(item, false, "Locking the only sub-stat would leave nothing to reforge.");
            return false;
        }

        GuildEconomyManager eco = GuildEconomyManager.Instance;
        long goldCost = item.GetRerollGoldCost(withLock);
        int dustCost = item.GetRerollDustCost(withLock);
        if (eco == null || eco.guildTreasuryGold < goldCost || eco.enhancementDust < dustCost)
        {
            OnSubStatsRerolled?.Invoke(item, false, "Not enough Gobog or Pamor Dust to reforge!");
            return false;
        }

        eco.guildTreasuryGold -= goldCost;
        eco.enhancementDust -= dustCost;

        for (int i = 0; i < item.subStats.Count; i++)
        {
            if (i == lockedStatIndex) continue;
            item.subStats[i] = new SubStat
            {
                statName = SubStatNames.Pool[UnityEngine.Random.Range(0, SubStatNames.Pool.Length)],
                value = EconomyBalanceExtensions.RollForgedSubStatValue(item.rarity)
            };
        }

        item.rerollCount++;
        item.statVersion++; // forces the wearer's passive/sub-stat cache to rebuild
        OnSubStatsRerolled?.Invoke(item, true, $"The Empu reforged {item.itemName}'s Pamor!");
        return true;
    }
}
