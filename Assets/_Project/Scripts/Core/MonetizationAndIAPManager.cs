using UnityEngine;
using System;
using System.Collections;

/// <summary>Bridge to a real store SDK (Unity IAP / Google Play Billing). See UnityIAPStoreProvider.</summary>
public interface IStorePurchaseProvider
{
    bool IsReady { get; }
    void Purchase(string sku, Action<string, bool, string> onResult);   // sku, success, failure reason
    void RestorePurchases(Action<string> onSkuRestored, Action<bool> onComplete);
    /// <summary>Localized price string from the store, or null if unknown.</summary>
    string GetLocalizedPrice(string sku);
}

/// <summary>Bridge to a rewarded-ad SDK. See AdMobRewardedProvider.</summary>
public interface IRewardedAdProvider
{
    bool IsAdReady { get; }
    void ShowRewardedAd(Action<bool> onComplete); // true = reward earned
}

public class MonetizationAndIAPManager : MonoBehaviour
{
    public static MonetizationAndIAPManager Instance;

    public event Action<PlayerIAPEntitlements> OnEntitlementsChanged;
    public event Action<EquipmentItem, int> OnAutoForgeCompleted;
    public event Action<string, string> OnPurchaseFailed;      // sku, reason
    public event Action OnRewardedAdUnavailable;
    /// <summary>Raised when the store finished initializing (localized prices are now available).</summary>
    public event Action OnStoreReady;

    public PlayerIAPEntitlements entitlements = new PlayerIAPEntitlements();

    [Tooltip("Development builds and the Editor grant purchases/rewards instantly when no store or ad provider is registered.")]
    public bool allowTestGrantsInDevBuilds = true;

    [Header("AdMob Rewarded Ad Units (defaults are Google's official TEST units: replace before release)")]
    public string androidRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    public string iosRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";

    public IStorePurchaseProvider StoreProvider { get; set; }
    public IRewardedAdProvider AdProvider { get; set; }

    public const string SKU_NO_ADS = "com.studio.majapahittycoon.noads";
    public const string SKU_VIP_PASS = "com.studio.majapahittycoon.mahapatihpass";
    public const string SKU_AUTO_FORGE = "com.studio.majapahittycoon.autoforge";
    public const string SKU_SCROLL_PACK = "com.studio.majapahittycoon.jimatpack10";

    /// <summary>Every product registered with the store. Only the Rajah Charm pack is consumable.</summary>
    public static readonly string[] AllSkus = { SKU_NO_ADS, SKU_VIP_PASS, SKU_AUTO_FORGE, SKU_SCROLL_PACK };
    public static bool IsConsumable(string sku) => sku == SKU_SCROLL_PACK;

    private const int AUTO_FORGE_MAX_ATTEMPTS = 100;
    private static readonly WaitForSeconds AutoForgeStepDelay = new WaitForSeconds(0.05f);

    private bool isAutoForging = false;
    public bool IsAutoForging => isAutoForging;

    void Awake() => Instance = this;

    private bool CanUseTestGrants => allowTestGrantsInDevBuilds && (Application.isEditor || Debug.isDebugBuild);

    // ------------------------------------------------------------------ Purchases

    public void RequestPurchase(string sku)
    {
        if (!IsConsumable(sku) && IsOwned(sku))
        {
            OnPurchaseFailed?.Invoke(sku, "You already own this item.");
            return;
        }

        if (StoreProvider != null)
        {
            StoreProvider.Purchase(sku, (purchasedSku, success, reason) =>
            {
                if (success) OnPurchaseSuccess(purchasedSku);
                else OnPurchaseFailed?.Invoke(purchasedSku, string.IsNullOrEmpty(reason) ? "Purchase was cancelled." : reason);
            });
            return;
        }

        if (CanUseTestGrants)
        {
            Debug.LogWarning($"[Majapahit Tycoon] No store provider registered. Test-granting '{sku}'.");
            OnPurchaseSuccess(sku);
            return;
        }

        OnPurchaseFailed?.Invoke(sku, "The Royal Shop is unavailable right now. Please try again later.");
    }

    /// <summary>True if a non-consumable SKU is already granted (used to skip duplicate restores).</summary>
    public bool IsOwned(string sku)
    {
        switch (sku)
        {
            case SKU_NO_ADS: return entitlements.hasNoAds;
            case SKU_VIP_PASS: return entitlements.hasVipPass;
            case SKU_AUTO_FORGE: return entitlements.hasAutoForge;
            default: return false;
        }
    }

    /// <summary>Store-localized price when available, otherwise <paramref name="fallback"/>.</summary>
    public string GetDisplayPrice(string sku, string fallback)
    {
        string price = StoreProvider != null && StoreProvider.IsReady ? StoreProvider.GetLocalizedPrice(sku) : null;
        return string.IsNullOrEmpty(price) ? fallback : price;
    }

    public void NotifyStoreReady() => OnStoreReady?.Invoke();

    public void RestorePurchases(Action<bool> onComplete = null)
    {
        if (StoreProvider == null)
        {
            onComplete?.Invoke(false);
            return;
        }
        StoreProvider.RestorePurchases(OnPurchaseSuccess, ok => onComplete?.Invoke(ok));
    }

    /// <summary>Applies a verified purchase. Call from the store provider after receipt validation.</summary>
    public void OnPurchaseSuccess(string productId)
    {
        switch (productId)
        {
            case SKU_NO_ADS:
                entitlements.hasNoAds = true;
                break;
            case SKU_VIP_PASS:
                entitlements.hasVipPass = true;
                entitlements.hasNoAds = true;
                ApplyVipBenefits();
                break;
            case SKU_AUTO_FORGE:
                entitlements.hasAutoForge = true;
                break;
            case SKU_SCROLL_PACK:
                if (GuildEconomyManager.Instance != null) GuildEconomyManager.Instance.protectionScrolls += 10;
                break;
            default:
                Debug.LogWarning($"[Majapahit Tycoon] Unknown product id '{productId}'.");
                return;
        }

        OnEntitlementsChanged?.Invoke(entitlements);
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    public void ApplyVipBenefits()
    {
        if (entitlements.hasVipPass && SaveAndOfflineManager.Instance != null)
        {
            SaveAndOfflineManager.Instance.maxOfflineHours = 24f;
            SaveAndOfflineManager.Instance.offlineEfficiency = 1.0f;
        }
    }

    // ------------------------------------------------------------------ Rewarded bonus

    public void RequestRewardedBonus(Action onRewardGranted, Action onUnavailable = null)
    {
        if (entitlements.hasNoAds || entitlements.hasVipPass)
        {
            onRewardGranted?.Invoke();
            return;
        }

        if (AdProvider != null && AdProvider.IsAdReady)
        {
            AdProvider.ShowRewardedAd(earned =>
            {
                if (earned) onRewardGranted?.Invoke();
                else onUnavailable?.Invoke();
            });
            return;
        }

        if (CanUseTestGrants)
        {
            Debug.LogWarning("[Majapahit Tycoon] No ad provider registered. Test-granting rewarded bonus.");
            onRewardGranted?.Invoke();
            return;
        }

        OnRewardedAdUnavailable?.Invoke();
        onUnavailable?.Invoke();
    }

    // ------------------------------------------------------------------ Auto-Forge

    public void StartAutoForge(EquipSlot slot, int tier, ItemRarity targetMinRarity)
    {
        if (!entitlements.hasAutoForge || isAutoForging || BlacksmithManager.Instance == null) return;
        StartCoroutine(AutoForgeRoutine(slot, tier, targetMinRarity));
    }

    private IEnumerator AutoForgeRoutine(EquipSlot slot, int tier, ItemRarity targetMinRarity)
    {
        isAutoForging = true;
        int attempts = 0;
        EquipmentItem finalItem = null;
        float rarityMult = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetBlacksmithRarityMultiplier() : 1.0f;

        while (attempts < AUTO_FORGE_MAX_ATTEMPTS)
        {
            EquipmentItem crafted = BlacksmithManager.Instance.CraftEquipment(slot, tier, rarityMult);
            if (crafted == null) break;
            attempts++;

            if (crafted.rarity >= targetMinRarity)
            {
                finalItem = crafted;
                if (TownShopManager.Instance != null) TownShopManager.Instance.ListItemInShop(crafted);
                break;
            }

            if (GuildEconomyManager.Instance != null) GuildEconomyManager.Instance.SalvageItem(crafted);
            yield return AutoForgeStepDelay;
        }

        isAutoForging = false;
        OnAutoForgeCompleted?.Invoke(finalItem, attempts);
    }
}
