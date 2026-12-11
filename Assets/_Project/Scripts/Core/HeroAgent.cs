using UnityEngine;
using System;
using System.Collections.Generic;

public class HeroAgent : MonoBehaviour
{
    public const int MAX_HERO_LEVEL = 50;
    public const float TOWN_REST_HP_RATIO = 0.35f;
    /// <summary>Attack power used by passives (venom, bursts, lifesteal) and boss damage shares.</summary>
    public const float ATTACK_POWER_FACTOR = 0.35f;

    /// <summary>Raised when a hero gains one or more levels.</summary>
    public static event Action<HeroAgent> OnHeroLeveledUp;
    /// <summary>Raised after a knocked-out hero returns to Trowulan. bool = healing was paid at Balai Usada.</summary>
    public static event Action<HeroAgent, bool> OnHeroRecoveredInTown;

    /// <summary>Raised when an equipment passive procs (burst, twin strike, venom finish...). float = value for floating text.</summary>
    public event Action<HeroAgent, EquipmentPassive, float> OnPassiveTriggered;

    public string heroName;
    public HeroJob job;
    public HeroGrade grade = HeroGrade.Normal;
    public int level = 1;
    public int experience = 0;
    public int personalGold = 100;
    public float baseAttack = 20f;
    public float currentHP = 100f;
    /// <summary>Base Max HP (saved). Use <see cref="EffectiveMaxHP"/> for gameplay, which includes gear passives.</summary>
    public float maxHP = 100f;

    public List<HeroTrait> traits = new List<HeroTrait>();
    public Dictionary<EquipSlot, EquipmentItem> equippedItems = new Dictionary<EquipSlot, EquipmentItem>();

    // ------------------------------------------------------------------ Passive cache
    private readonly HeroPassiveModifiers passiveCache = new HeroPassiveModifiers();
    private EquipmentItem cachedWeapon, cachedArmor, cachedAccessory;
    private int cachedWeaponVer, cachedArmorVer, cachedAccessoryVer;
    private bool passiveCacheBuilt;
    private int burstAttackCounter;

    /// <summary>
    /// Aggregated passive + sub-stat modifiers. Rebuilt only when an equipped item reference changes
    /// or an item's sub-stats are reforged (3 lookups + 3 int compares per access, no strings, no allocations).
    /// </summary>
    public HeroPassiveModifiers Passives
    {
        get
        {
            EnsurePassiveCache();
            return passiveCache;
        }
    }

    public void InvalidatePassiveCache() => passiveCacheBuilt = false;

    private void EnsurePassiveCache()
    {
        EquipmentItem w = GetEquipped(EquipSlot.Weapon);
        EquipmentItem a = GetEquipped(EquipSlot.Armor);
        EquipmentItem c = GetEquipped(EquipSlot.Accessory);
        int wv = w != null ? w.statVersion : 0, av = a != null ? a.statVersion : 0, cv = c != null ? c.statVersion : 0;
        if (passiveCacheBuilt && w == cachedWeapon && a == cachedArmor && c == cachedAccessory &&
            wv == cachedWeaponVer && av == cachedArmorVer && cv == cachedAccessoryVer) return;

        cachedWeapon = w; cachedArmor = a; cachedAccessory = c;
        cachedWeaponVer = wv; cachedArmorVer = av; cachedAccessoryVer = cv;
        passiveCache.Reset();
        passiveCache.AddItem(w);
        passiveCache.AddItem(a);
        passiveCache.AddItem(c);
        passiveCache.ClampTotals();
        passiveCacheBuilt = true;

        if (passiveCache.burstEveryNthAttack <= 0) burstAttackCounter = 0;
        float effectiveMax = maxHP * passiveCache.maxHpMultiplier;
        if (currentHP > effectiveMax) currentHP = effectiveMax;
    }

    // ------------------------------------------------------------------ Stats

    public bool IsKnockedOut => currentHP <= 0f;
    public float EffectiveMaxHP => maxHP * Passives.maxHpMultiplier;
    public float HealthRatio
    {
        get
        {
            float max = EffectiveMaxHP;
            return max > 0f ? Mathf.Clamp01(currentHP / max) : 0f;
        }
    }

    public bool HasTrait(HeroTraitType targetTrait)
    {
        for (int i = 0; i < traits.Count; i++)
        {
            if (traits[i].traitType == targetTrait) return true;
        }
        return false;
    }

    public float GetTraitMultiplier(HeroTraitType targetTrait, float bonusAmount)
    {
        return HasTrait(targetTrait) ? (1f + bonusAmount) : 1f;
    }

    public int CalculateCombatPower()
    {
        float gradeMult = 1f + ((int)grade * 0.25f);
        float baseCP = ((level * 50f) + (baseAttack * 2f)) * gradeMult * GetTraitMultiplier(HeroTraitType.Berserker, 0.20f);
        foreach (var kvp in equippedItems)
        {
            if (kvp.Value != null) baseCP += kvp.Value.GetTotalPower();
        }
        return Mathf.RoundToInt(baseCP * Passives.combatPowerMultiplier);
    }

    public float GetAttackPower() => CalculateCombatPower() * ATTACK_POWER_FACTOR;

    // ------------------------------------------------------------------ Equipment

    public EquipmentItem GetEquipped(EquipSlot slot)
    {
        EquipmentItem item;
        return equippedItems.TryGetValue(slot, out item) ? item : null;
    }

    public bool IsUpgradeOverCurrent(EquipmentItem candidate)
    {
        if (candidate == null) return false;
        EquipmentItem current = GetEquipped(candidate.slot);
        return current == null || candidate.GetTotalPower() > current.GetTotalPower();
    }

    /// <summary>Equips the item if stronger; the weaker item (new or replaced) is salvaged into Pamor Dust.</summary>
    public bool TryEquipBetterItem(EquipmentItem newItem)
    {
        if (newItem == null) return false;
        GuildEconomyManager economy = GuildEconomyManager.Instance;

        if (IsUpgradeOverCurrent(newItem))
        {
            EquipmentItem replaced = GetEquipped(newItem.slot);
            equippedItems[newItem.slot] = newItem;
            EnsurePassiveCache();
            if (replaced != null && economy != null) economy.SalvageItem(replaced);
            return true;
        }

        if (economy != null) economy.SalvageItem(newItem);
        return false;
    }

    // ------------------------------------------------------------------ Passive combat hooks

    /// <summary>Counts one attack toward Smith's Oath / Pamor Radiance. Returns true when the burst fires.</summary>
    public bool RegisterAttackForBurst()
    {
        HeroPassiveModifiers p = Passives;
        if (p.burstEveryNthAttack <= 0) return false;

        burstAttackCounter++;
        if (burstAttackCounter < p.burstEveryNthAttack) return false;

        burstAttackCounter = 0;
        return true;
    }

    /// <summary>Living Roots regeneration for <paramref name="seconds"/> of simulated time.</summary>
    public void TickPassiveRegen(float seconds)
    {
        float regen = Passives.hpRegenPerSecond;
        if (regen <= 0f || IsKnockedOut || seconds <= 0f) return;
        Heal(EffectiveMaxHP * regen * seconds);
    }

    /// <summary>Heals for the lifesteal share of <paramref name="damageDealt"/>. Returns HP restored.</summary>
    public float ApplyLifesteal(float damageDealt)
    {
        float ls = Passives.lifesteal;
        if (ls <= 0f || damageDealt <= 0f || IsKnockedOut) return 0f;
        float before = currentHP;
        Heal(damageDealt * ls);
        return currentHP - before;
    }

    public void NotifyPassiveTriggered(EquipmentPassive passive, float value)
    {
        OnPassiveTriggered?.Invoke(this, passive, value);
    }

    // ------------------------------------------------------------------ Progression

    public static int GetExpRequiredForLevel(int lvl) => Mathf.RoundToInt(100f * Mathf.Pow(1.35f, Mathf.Max(0, lvl - 1)));

    public void AddExperience(int baseAmount)
    {
        if (baseAmount <= 0 || level >= MAX_HERO_LEVEL) return;

        experience += Mathf.RoundToInt(baseAmount * GetTraitMultiplier(HeroTraitType.QuickLearner, 0.30f));
        bool leveledUp = false;

        while (level < MAX_HERO_LEVEL && experience >= GetExpRequiredForLevel(level))
        {
            experience -= GetExpRequiredForLevel(level);
            level++;
            maxHP = Mathf.Round(maxHP * 1.06f);
            baseAttack = Mathf.Round(baseAttack * 1.05f * 10f) / 10f;
            leveledUp = true;
        }

        if (level >= MAX_HERO_LEVEL) experience = 0;

        if (leveledUp)
        {
            if (!IsKnockedOut) currentHP = EffectiveMaxHP;
            OnHeroLeveledUp?.Invoke(this);
        }
    }

    // ------------------------------------------------------------------ Health

    /// <param name="allowTownRecovery">False during boss raids: knocked-out heroes stay down until the raid ends.</param>
    public void TakeDamage(float dmg, bool allowTownRecovery = true)
    {
        if (dmg <= 0f || IsKnockedOut) return;

        currentHP = Mathf.Max(0f, currentHP - dmg);
        if (IsKnockedOut && allowTownRecovery) RecoverInTown();
    }

    /// <summary>Hero walks back to Trowulan: pays Balai Usada for a full heal if possible (otherwise rests for free), then browses Pasar Bubat.</summary>
    public void RecoverInTown()
    {
        bool paidHealing = false;
        GuildEconomyManager economy = GuildEconomyManager.Instance;
        if (economy != null)
        {
            paidHealing = economy.HeroBuySuppliesAtTown(this, economy.GetHealingCost(this));
        }

        if (!paidHealing)
        {
            currentHP = Mathf.Max(currentHP, Mathf.Round(EffectiveMaxHP * TOWN_REST_HP_RATIO));
        }

        if (TownShopManager.Instance != null) TownShopManager.Instance.HeroBrowseAndBuy(this);

        OnHeroRecoveredInTown?.Invoke(this, paidHealing);
    }

    public void Heal(float amount)
    {
        if (IsKnockedOut || amount <= 0f) return;
        currentHP = Mathf.Min(EffectiveMaxHP, currentHP + amount);
    }

    public void HealFull() => currentHP = EffectiveMaxHP;
}
