using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IAPShopUIController : MonoBehaviour
{
    public Button buyNoAdsButton;
    public TMP_Text noAdsPriceOrStatusText;

    public Button buyVipPassButton;
    public TMP_Text vipPassPriceOrStatusText;

    public Button buyAutoForgeButton;
    public TMP_Text autoForgePriceOrStatusText;

    public Button buyScrollPackButton;
    public TMP_Text scrollPackPriceText;

    public Button restorePurchasesButton;

    [Header("Fallback prices (shown until Google Play returns localized prices)")]
    public string noAdsPrice = "$3.99";
    public string vipPassPrice = "$9.99";
    public string autoForgePrice = "$4.99";
    public string scrollPackPrice = "$2.99";

    private MonetizationAndIAPManager subscribedIap;
    private string pendingPurchaseName;

    void OnEnable()
    {
        subscribedIap = MonetizationAndIAPManager.Instance;
        if (subscribedIap != null)
        {
            subscribedIap.OnEntitlementsChanged += HandleEntitlementsChanged;
            subscribedIap.OnPurchaseFailed += HandlePurchaseFailed;
            subscribedIap.OnStoreReady += HandleStoreReady;
            RefreshShopStatus(subscribedIap.entitlements);
        }
        SetupShopButtons();
    }

    void OnDisable()
    {
        if (subscribedIap != null)
        {
            subscribedIap.OnEntitlementsChanged -= HandleEntitlementsChanged;
            subscribedIap.OnPurchaseFailed -= HandlePurchaseFailed;
            subscribedIap.OnStoreReady -= HandleStoreReady;
        }
        pendingPurchaseName = null;
        subscribedIap = null;
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private void SetupShopButtons()
    {
        Bind(buyNoAdsButton, () => InitiatePurchase(MonetizationAndIAPManager.SKU_NO_ADS, "No-Ads Pack"));
        Bind(buyVipPassButton, () => InitiatePurchase(MonetizationAndIAPManager.SKU_VIP_PASS, "Mahapatih VIP Pass"));
        Bind(buyAutoForgeButton, () => InitiatePurchase(MonetizationAndIAPManager.SKU_AUTO_FORGE, "Besalen Auto-Forge"));
        Bind(buyScrollPackButton, () => InitiatePurchase(MonetizationAndIAPManager.SKU_SCROLL_PACK, "10x Rajah Charms"));

        Bind(restorePurchasesButton, () =>
        {
            MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
            if (iap == null) return;
            Toast("Checking your Google Play purchase history...");
            iap.RestorePurchases(ok => Toast(ok ? "Purchases restored!" : "No purchases could be restored right now."));
        });
    }

    private void InitiatePurchase(string sku, string displayName)
    {
        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
        if (iap == null) return;

        // The thank-you toast appears only once the store confirms (see HandleEntitlementsChanged).
        pendingPurchaseName = displayName;
        iap.RequestPurchase(sku);
    }

    private void HandleEntitlementsChanged(PlayerIAPEntitlements ent)
    {
        RefreshShopStatus(ent);
        if (pendingPurchaseName == null) return;
        Toast($"Thank you! {pendingPurchaseName} is now active.");
        pendingPurchaseName = null;
    }

    private void HandleStoreReady()
    {
        if (subscribedIap != null) RefreshShopStatus(subscribedIap.entitlements);
    }

    // Failure reasons are shown by GameHUDController; here we only clear the pending state.
    private void HandlePurchaseFailed(string sku, string reason) => pendingPurchaseName = null;

    private void RefreshShopStatus(PlayerIAPEntitlements ent)
    {
        if (ent == null) return;
        MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;

        SetState(buyNoAdsButton, noAdsPriceOrStatusText, ent.hasNoAds, "OWNED", Price(iap, MonetizationAndIAPManager.SKU_NO_ADS, noAdsPrice));
        SetState(buyVipPassButton, vipPassPriceOrStatusText, ent.hasVipPass, "ACTIVE", Price(iap, MonetizationAndIAPManager.SKU_VIP_PASS, vipPassPrice));
        SetState(buyAutoForgeButton, autoForgePriceOrStatusText, ent.hasAutoForge, "UNLOCKED", Price(iap, MonetizationAndIAPManager.SKU_AUTO_FORGE, autoForgePrice));

        if (buyScrollPackButton != null) buyScrollPackButton.interactable = true;
        if (scrollPackPriceText != null) scrollPackPriceText.text = Price(iap, MonetizationAndIAPManager.SKU_SCROLL_PACK, scrollPackPrice);
    }

    /// <summary>Google Play localized price once the store is ready, otherwise the Inspector fallback.</summary>
    private static string Price(MonetizationAndIAPManager iap, string sku, string fallback)
    {
        return iap != null ? iap.GetDisplayPrice(sku, fallback) : fallback;
    }

    private static void SetState(Button button, TMP_Text label, bool owned, string ownedText, string price)
    {
        if (button != null) button.interactable = !owned;
        if (label != null) label.text = owned ? ownedText : price;
    }

    private static void Toast(string message)
    {
        if (GameHUDController.Instance != null) GameHUDController.Instance.ShowToast(message);
    }
}
