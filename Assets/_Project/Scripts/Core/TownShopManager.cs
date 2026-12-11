using UnityEngine;
using System;
using System.Collections.Generic;

public class TownShopManager : MonoBehaviour
{
    public static TownShopManager Instance;

    public event Action OnRackChanged;
    public event Action<HeroAgent, EquipmentItem, int> OnItemSoldToHero;

    public event Action<EquipSlot> OnHotDemandChanged;

    public List<EquipmentItem> shopDisplayRack = new List<EquipmentItem>();

    /// <summary>Today's Pasar Bubat "Hot Demand" slot (+50% sell price). Deterministic per UTC day.</summary>
    public EquipSlot hotDemandSlot = EquipSlot.Weapon;
    public int hotDemandDayKey;

    private SaveAndOfflineManager subscribedSave;

    void Awake()
    {
        Instance = this;
        RefreshHotDemand(EconomyBalanceExtensions.GetUtcDayKey(DateTime.UtcNow));
    }

    void Start()
    {
        subscribedSave = SaveAndOfflineManager.Instance;
        if (subscribedSave != null) subscribedSave.OnDailyReset += RefreshHotDemand;
    }

    void OnDestroy()
    {
        if (subscribedSave != null) subscribedSave.OnDailyReset -= RefreshHotDemand;
    }

    public void RefreshHotDemand(int utcDayKey)
    {
        EquipSlot slot = EconomyBalanceExtensions.GetHotDemandSlot(utcDayKey);
        bool changed = slot != hotDemandSlot || utcDayKey != hotDemandDayKey;
        hotDemandSlot = slot;
        hotDemandDayKey = utcDayKey;
        if (changed) OnHotDemandChanged?.Invoke(slot);
    }

    public bool IsHotDemand(EquipmentItem item) => item != null && item.slot == hotDemandSlot;

    public void ListItemInShop(EquipmentItem item)
    {
        if (item == null) return;
        shopDisplayRack.Add(item);
        OnRackChanged?.Invoke();
    }

    public void ReplaceRack(List<EquipmentItem> items)
    {
        shopDisplayRack = items ?? new List<EquipmentItem>();
        OnRackChanged?.Invoke();
    }

    /// <summary>Pasar Bubat price. Market upgrades raise what heroes pay into the treasury.</summary>
    public int GetSellPrice(EquipmentItem item)
    {
        int craftCost = BlacksmithManager.Instance != null
            ? BlacksmithManager.Instance.GetCraftGoldCost(item.tier)
            : Mathf.RoundToInt(100 * Mathf.Pow(1.5f, item.tier - 1));
        float marketBonus = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetMarketTaxBonus() : 0f;
        float hot = IsHotDemand(item) ? EconomyBalanceExtensions.HOT_DEMAND_PRICE_MULTIPLIER : 1f;
        return Mathf.RoundToInt(craftCost * (1.4f + (int)item.rarity * 0.5f) * (1f + marketBonus) * hot);
    }

    public void HeroBrowseAndBuy(HeroAgent hero)
    {
        if (hero == null || shopDisplayRack.Count == 0) return;
        GuildEconomyManager eco = GuildEconomyManager.Instance;
        bool changed = false;

        for (int i = shopDisplayRack.Count - 1; i >= 0; i--)
        {
            EquipmentItem item = shopDisplayRack[i];
            if (item == null) { shopDisplayRack.RemoveAt(i); changed = true; continue; }

            int price = GetSellPrice(item);
            if (!hero.IsUpgradeOverCurrent(item) || hero.personalGold < price) continue;

            hero.personalGold -= price;
            if (eco != null) eco.guildTreasuryGold += Mathf.RoundToInt(price * SumpahPalapaPrestigeManager.TreasuryIncomeMultiplier);
            hero.TryEquipBetterItem(item);
            shopDisplayRack.RemoveAt(i);
            changed = true;
            OnItemSoldToHero?.Invoke(hero, item, price);
        }

        if (changed) OnRackChanged?.Invoke();
    }
}
