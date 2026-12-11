using UnityEngine;
using System;

public class GuildEconomyManager : MonoBehaviour
{
    public const float BASE_TAX_RATE = 0.30f;
    public const float VIP_TAX_BONUS = 0.20f;
    public const float MIN_TAX_RATE = 0.10f;
    public const float MAX_TAX_RATE = 0.80f;
    public const int BASE_HEALING_COST = 30;

    public static GuildEconomyManager Instance;

    public long guildTreasuryGold = 500;
    public int enhancementDust = 0;
    public int monsterMaterials = 100;
    public int protectionScrolls = 2;
    public ItemRarity autoSalvageThreshold = ItemRarity.Uncommon;

    /// <summary>Gobog that entered the treasury from guild tax (live + offline). Used by decrees, prestige and FTUE.</summary>
    public event Action<int> OnTaxCollected;

    void Awake() => Instance = this;

    public float GetCurrentTaxRate()
    {
        float taxRate = BASE_TAX_RATE;
        if (TownUpgradeManager.Instance != null) taxRate += TownUpgradeManager.Instance.GetMarketTaxBonus();

        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (iap != null && iap.entitlements.hasVipPass) taxRate += VIP_TAX_BONUS;

        return Mathf.Clamp(taxRate, MIN_TAX_RATE, MAX_TAX_RATE);
    }

    /// <summary>Splits hunting income: the guild tax goes to the treasury, the rest to the hero's purse.</summary>
    /// <returns>Gobog that entered the Guild Treasury.</returns>
    public int AddHeroGoldAndTax(HeroAgent hero, int grossGold)
    {
        if (grossGold <= 0) return 0;

        int guildTax = Mathf.RoundToInt(grossGold * GetCurrentTaxRate());
        if (hero != null) hero.personalGold += Mathf.Max(0, grossGold - guildTax);

        // Wilwatikta Treasury multiplies what the treasury receives; heroes keep the same share.
        int treasuryCredit = Mathf.RoundToInt(guildTax * SumpahPalapaPrestigeManager.TreasuryIncomeMultiplier);
        guildTreasuryGold += treasuryCredit;
        if (treasuryCredit > 0) OnTaxCollected?.Invoke(treasuryCredit);
        return treasuryCredit;
    }

    public int GetSalvageValue(EquipmentItem item)
    {
        if (item == null) return 0;
        return (item.tier * 2) * ((int)item.rarity + 1) * (1 + item.upgradeLevel / 3);
    }

    /// <summary>Converts an item into Pamor Dust. Returns the dust gained.</summary>
    public int SalvageItem(EquipmentItem item)
    {
        int dust = GetSalvageValue(item);
        enhancementDust += dust;
        return dust;
    }

    public void ProcessDroppedItem(HeroAgent hero, EquipmentItem item)
    {
        if (item == null) return;
        if (item.rarity <= autoSalvageThreshold || hero == null)
        {
            SalvageItem(item);
            return;
        }
        hero.TryEquipBetterItem(item);
    }

    public int GetHealingCost(HeroAgent hero)
    {
        if (hero == null) return BASE_HEALING_COST;
        float levelScale = 1f + (hero.level - 1) * 0.10f;
        float frugal = hero.HasTrait(HeroTraitType.Frugal) ? 0.8f : 1f;
        return Mathf.RoundToInt(BASE_HEALING_COST * levelScale * frugal);
    }

    /// <summary>Hero buys Jamu elixirs at Balai Usada. Returns true if the hero could afford a full heal.</summary>
    public bool HeroBuySuppliesAtTown(HeroAgent hero, int cost)
    {
        if (hero == null || hero.personalGold < cost) return false;

        hero.personalGold -= cost;
        float clinicMult = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetClinicIncomeMultiplier() : 1.0f;
        guildTreasuryGold += Mathf.RoundToInt(cost * clinicMult);
        hero.HealFull();
        return true;
    }
}
