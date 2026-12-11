#if UNITY_PURCHASING
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using Unity.Services.Core;
using System;
using System.Collections.Generic;
#if MAJAPAHIT_RECEIPT_VALIDATION
using UnityEngine.Purchasing.Security;
#endif

/// <summary>
/// Unity IAP (com.unity.purchasing 4.x) bridge for Google Play Billing.
/// Compiled only when UNITY_PURCHASING is defined (set automatically by MajapahitSdkDefineSymbols when the package is installed).
///
/// Receipt validation: generate the Google Play tangle (Services > In-App Purchasing > Receipt Validation Obfuscator),
/// then add the scripting define MAJAPAHIT_RECEIPT_VALIDATION to enable local validation below.
/// </summary>
public class UnityIAPStoreProvider : IStorePurchaseProvider, IDetailedStoreListener
{
    private readonly string[] skus;
    private readonly Func<string, bool> isConsumable;
    private readonly Action<string> grantPurchase;
    private readonly Func<string, bool> isAlreadyOwned;
    private readonly Action onReady;

    private readonly Dictionary<string, Action<string, bool, string>> pendingPurchases = new Dictionary<string, Action<string, bool, string>>();
    private IStoreController controller;
    private bool isInitializing;

    public bool IsReady => controller != null;

    public UnityIAPStoreProvider(string[] skus, Func<string, bool> isConsumable, Action<string> grantPurchase,
                                 Func<string, bool> isAlreadyOwned, Action onReady)
    {
        this.skus = skus;
        this.isConsumable = isConsumable;
        this.grantPurchase = grantPurchase;
        this.isAlreadyOwned = isAlreadyOwned;
        this.onReady = onReady;
    }

    public async void Initialize()
    {
        if (IsReady || isInitializing) return;
        isInitializing = true;

        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
        }
        catch (Exception e)
        {
            // IAP still works without Unity Gaming Services; analytics features are simply disabled.
            Debug.LogWarning($"[Majapahit Tycoon] Unity Services init failed: {e.Message}");
        }

        ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
        foreach (string sku in skus)
            builder.AddProduct(sku, isConsumable(sku) ? ProductType.Consumable : ProductType.NonConsumable);

        UnityPurchasing.Initialize(this, builder);
    }

    // ------------------------------------------------------------------ IStorePurchaseProvider

    public void Purchase(string sku, Action<string, bool, string> onResult)
    {
        if (!IsReady)
        {
            onResult?.Invoke(sku, false, "The Royal Shop is still connecting to Google Play. Please try again in a moment.");
            if (!isInitializing) Initialize();
            return;
        }

        Product product = controller.products.WithID(sku);
        if (product == null || !product.availableToPurchase)
        {
            onResult?.Invoke(sku, false, "This item is not available right now.");
            return;
        }

        if (pendingPurchases.ContainsKey(sku))
        {
            onResult?.Invoke(sku, false, "This purchase is already in progress.");
            return;
        }

        pendingPurchases[sku] = onResult;
        controller.InitiatePurchase(product);
    }

    public void RestorePurchases(Action<string> onSkuRestored, Action<bool> onComplete)
    {
        if (!IsReady)
        {
            onComplete?.Invoke(false);
            return;
        }

        // Google Play: owned non-consumables carry a receipt after initialization.
        bool restoredAny = false;
        foreach (Product p in controller.products.all)
        {
            if (p.definition.type != ProductType.NonConsumable || !p.hasReceipt) continue;
            if (isAlreadyOwned(p.definition.id)) continue;
            onSkuRestored?.Invoke(p.definition.id);
            restoredAny = true;
        }
        onComplete?.Invoke(restoredAny);
    }

    public string GetLocalizedPrice(string sku)
    {
        if (!IsReady) return null;
        Product product = controller.products.WithID(sku);
        return product != null && product.metadata != null ? product.metadata.localizedPriceString : null;
    }

    // ------------------------------------------------------------------ IStoreListener / IDetailedStoreListener

    public void OnInitialized(IStoreController storeController, IExtensionProvider extensionProvider)
    {
        controller = storeController;
        isInitializing = false;

        // Reinstall / new device: silently re-grant non-consumables the player already owns.
        RestorePurchases(grantPurchase, null);
        onReady?.Invoke();
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        OnInitializeFailed(error, null);
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        isInitializing = false;
        Debug.LogError($"[Majapahit Tycoon] Unity IAP init failed: {error} {message}");
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        Product product = args.purchasedProduct;
        string sku = product.definition.id;

        if (!IsReceiptValid(product))
        {
            CompletePending(sku, false, "We couldn't verify this purchase. You have not been charged twice. Please contact support.");
            return PurchaseProcessingResult.Complete;
        }

        Action<string, bool, string> callback;
        if (pendingPurchases.TryGetValue(sku, out callback))
        {
            pendingPurchases.Remove(sku);
            callback?.Invoke(sku, true, null); // manager grants via its own callback
        }
        else
        {
            // Deferred / interrupted purchase delivered on a later launch.
            if (isConsumable(sku) || !isAlreadyOwned(sku)) grantPurchase(sku);
        }

        // Entitlements are saved immediately by MonetizationAndIAPManager.OnPurchaseSuccess, so we can complete now.
        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        CompletePending(product != null ? product.definition.id : "", false, DescribeFailure(failureReason));
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
    {
        CompletePending(product != null ? product.definition.id : failureDescription.productId, false, DescribeFailure(failureDescription.reason));
    }

    // ------------------------------------------------------------------ Helpers

    private void CompletePending(string sku, bool success, string reason)
    {
        Action<string, bool, string> callback;
        if (!pendingPurchases.TryGetValue(sku, out callback)) return;
        pendingPurchases.Remove(sku);
        callback?.Invoke(sku, success, reason);
    }

    private static string DescribeFailure(PurchaseFailureReason reason)
    {
        switch (reason)
        {
            case PurchaseFailureReason.UserCancelled: return "Purchase cancelled.";
            case PurchaseFailureReason.PaymentDeclined: return "Payment was declined. Please check your Google Play payment method.";
            case PurchaseFailureReason.DuplicateTransaction: return "This purchase was already completed. Try Restore Purchases.";
            case PurchaseFailureReason.PurchasingUnavailable: return "Purchasing is unavailable on this device right now.";
            default: return "The purchase could not be completed. Please try again later.";
        }
    }

    private static bool IsReceiptValid(Product product)
    {
#if MAJAPAHIT_RECEIPT_VALIDATION && !UNITY_EDITOR
        try
        {
            CrossPlatformValidator validator = new CrossPlatformValidator(GooglePlayTangle.Data(), AppleTangle.Data(), Application.identifier);
            validator.Validate(product.receipt);
            return true;
        }
        catch (IAPSecurityException e)
        {
            Debug.LogError($"[Majapahit Tycoon] Invalid receipt for {product.definition.id}: {e.Message}");
            return false;
        }
#else
        return true;
#endif
    }
}
#endif
