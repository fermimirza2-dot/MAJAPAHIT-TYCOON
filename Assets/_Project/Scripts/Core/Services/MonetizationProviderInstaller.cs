using UnityEngine;

/// <summary>
/// Registers the concrete store / ad bridges with MonetizationAndIAPManager after the first scene loads.
/// With no SDK installed this does nothing and the manager keeps its Editor/dev-build test grants.
/// </summary>
public static class MonetizationProviderInstaller
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallProviders()
    {
        MonetizationAndIAPManager manager = MonetizationAndIAPManager.Instance;
        if (manager == null) return;

#if UNITY_PURCHASING
        if (manager.StoreProvider == null)
        {
            UnityIAPStoreProvider store = new UnityIAPStoreProvider(
                MonetizationAndIAPManager.AllSkus,
                MonetizationAndIAPManager.IsConsumable,
                manager.OnPurchaseSuccess,
                manager.IsOwned,
                manager.NotifyStoreReady);
            manager.StoreProvider = store;
            store.Initialize();
        }
#endif

#if GOOGLE_MOBILE_ADS
        if (manager.AdProvider == null)
        {
            string unitId = Application.platform == RuntimePlatform.IPhonePlayer
                ? manager.iosRewardedAdUnitId
                : manager.androidRewardedAdUnitId;
            AdMobRewardedProvider ads = new AdMobRewardedProvider(unitId);
            manager.AdProvider = ads;
            ads.Initialize();
        }
#endif
    }

    /// <summary>Which bridges were compiled into this build (for debug overlays / logs).</summary>
    public static string GetActiveBridgesDescription()
    {
        string store = "Store: test grants (no SDK)";
        string ads = "Ads: test grants (no SDK)";
#if UNITY_PURCHASING
        store = "Store: Unity IAP";
#endif
#if GOOGLE_MOBILE_ADS
        ads = "Ads: AdMob Rewarded";
#endif
        return store + " | " + ads;
    }
}
