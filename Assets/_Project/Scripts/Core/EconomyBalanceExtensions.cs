using UnityEngine;
using System;

/// <summary>
/// Long-term economy sinks and their tuning in one place: Pamor Reforging costs, Pasar Bubat Hot Demand,
/// Expedition Rations, UTC day keys and Wandering Merchant windows. Pure math, no state.
/// </summary>
public static class EconomyBalanceExtensions
{
    // ------------------------------------------------------------------ Pamor Reforging (sub-stat reroll)
    public const int REROLL_BASE_GOLD_PER_TIER = 150;
    public const int REROLL_BASE_DUST_PER_TIER = 20;
    /// <summary>Each previous reforge of the same item raises its next cost by 25% (endless late-game sink).</summary>
    public const float REROLL_ESCALATION_PER_USE = 0.25f;
    public const int REROLL_LOCK_COST_MULTIPLIER = 2;

    public static long GetRerollGoldCost(this EquipmentItem item, bool withLock)
    {
        float escalation = 1f + item.rerollCount * REROLL_ESCALATION_PER_USE;
        long cost = (long)Math.Round(REROLL_BASE_GOLD_PER_TIER * Math.Max(1, item.tier) * escalation);
        return withLock ? cost * REROLL_LOCK_COST_MULTIPLIER : cost;
    }

    public static int GetRerollDustCost(this EquipmentItem item, bool withLock)
    {
        float escalation = 1f + item.rerollCount * REROLL_ESCALATION_PER_USE;
        int cost = Mathf.RoundToInt(REROLL_BASE_DUST_PER_TIER * Mathf.Max(1, item.tier) * escalation);
        return withLock ? cost * REROLL_LOCK_COST_MULTIPLIER : cost;
    }

    /// <summary>Sub-stat value range used by both Besalen forging and reforging.</summary>
    public static float RollForgedSubStatValue(ItemRarity rarity)
    {
        float val = UnityEngine.Random.Range(6f, 16f) * (1f + (int)rarity * 0.2f);
        return Mathf.Round(val * 10f) / 10f;
    }

    public static float GetMaxForgedSubStatValue(ItemRarity rarity) => 16f * (1f + (int)rarity * 0.2f);
    public static float GetMinForgedSubStatValue(ItemRarity rarity) => 6f * (1f + (int)rarity * 0.2f);

    // ------------------------------------------------------------------ Pasar Bubat Hot Demand
    public const float HOT_DEMAND_PRICE_MULTIPLIER = 1.5f;

    /// <summary>Deterministic per UTC day, so every player sees the same Hot Demand slot and nothing needs saving.</summary>
    public static EquipSlot GetHotDemandSlot(int utcDayKey)
    {
        unchecked
        {
            uint h = (uint)utcDayKey * 2654435761u;
            h ^= h >> 13;
            return (EquipSlot)(h % 3u);
        }
    }

    // ------------------------------------------------------------------ Expedition Rations
    public const int RATIONS_FROM_TIER = 5;
    /// <summary>Ration per living hero per sim tick, as a share of one kill's gross Gobog in that tier.</summary>
    public const float RATION_SHARE_OF_KILL_GOLD = 0.03f;
    /// <summary>Unsupplied squads still fight, at this CP efficiency (never a soft-lock).</summary>
    public const float UNSUPPLIED_EFFICIENCY = 0.85f;

    public static int GetRationPerHero(int tier)
    {
        if (tier < RATIONS_FROM_TIER) return 0;
        return Mathf.CeilToInt(WorldMapManager.GetGoldPerKill(tier) * RATION_SHARE_OF_KILL_GOLD);
    }

    // ------------------------------------------------------------------ Calendar helpers (UTC, allocation-free)

    /// <summary>yyyyMMdd as an int, e.g. 20261209.</summary>
    public static int GetUtcDayKey(DateTime utcNow) => utcNow.Year * 10000 + utcNow.Month * 100 + utcNow.Day;

    // ------------------------------------------------------------------ Wandering Spice Merchant
    public const int MERCHANT_CYCLE_HOURS = 8;
    public const int MERCHANT_OPEN_HOURS = 2;
    private static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// The merchant visits for 2 hours at the start of every 8-hour UTC cycle (00:00, 08:00, 16:00 UTC).
    /// </summary>
    public static int GetMerchantWindow(DateTime utcNow, out bool isOpen, out double secondsUntilChange)
    {
        double totalHours = (utcNow - Epoch).TotalHours;
        int window = (int)Math.Floor(totalHours / MERCHANT_CYCLE_HOURS);
        double hoursIntoCycle = totalHours - window * (double)MERCHANT_CYCLE_HOURS;
        isOpen = hoursIntoCycle < MERCHANT_OPEN_HOURS;
        secondsUntilChange = (isOpen ? MERCHANT_OPEN_HOURS - hoursIntoCycle : MERCHANT_CYCLE_HOURS - hoursIntoCycle) * 3600.0;
        return window;
    }
}
