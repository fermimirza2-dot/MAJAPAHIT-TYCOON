// Compile-only stubs mirroring Unity IAP 4.x and Google Mobile Ads v8+ public APIs used by the bridges.
using System; using System.Threading.Tasks;
namespace Unity.Services.Core {
  public enum ServicesInitializationState { Uninitialized, Initializing, Initialized }
  public static class UnityServices { public static ServicesInitializationState State; public static Task InitializeAsync() => Task.CompletedTask; } }
namespace UnityEngine.Purchasing.Extension { public interface IPurchasingModule {} }
namespace UnityEngine.Purchasing {
  using UnityEngine.Purchasing.Extension;
  public enum ProductType { Consumable, NonConsumable, Subscription }
  public enum InitializationFailureReason { PurchasingUnavailable, NoProductsAvailable, AppNotKnown }
  public enum PurchaseFailureReason { PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable, SignatureInvalid, UserCancelled, PaymentDeclined, DuplicateTransaction, Unknown }
  public enum PurchaseProcessingResult { Complete, Pending }
  public class ProductDefinition { public string id; public ProductType type; }
  public class ProductMetadata { public string localizedPriceString; }
  public class Product { public ProductDefinition definition; public ProductMetadata metadata; public bool availableToPurchase, hasReceipt; public string receipt; }
  public class ProductCollection { public Product WithID(string id) => null; public Product[] all; }
  public interface IStoreController { ProductCollection products { get; } void InitiatePurchase(Product p); }
  public interface IExtensionProvider { }
  public class PurchaseEventArgs { public Product purchasedProduct; }
  public class PurchaseFailureDescription { public string productId; public PurchaseFailureReason reason; public string message; }
  public interface IStoreListener {
    void OnInitializeFailed(InitializationFailureReason error); void OnInitializeFailed(InitializationFailureReason error, string message);
    PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e); void OnPurchaseFailed(Product p, PurchaseFailureReason r);
    void OnInitialized(IStoreController c, IExtensionProvider e); }
  public interface IDetailedStoreListener : IStoreListener { void OnPurchaseFailed(Product p, PurchaseFailureDescription d); }
  public class StandardPurchasingModule : IPurchasingModule { public static StandardPurchasingModule Instance() => null; }
  public class ConfigurationBuilder { public static ConfigurationBuilder Instance(IPurchasingModule m, params IPurchasingModule[] r) => null; public ConfigurationBuilder AddProduct(string id, ProductType t) => this; }
  public static class UnityPurchasing { public static void Initialize(IDetailedStoreListener l, ConfigurationBuilder b) { } public static void Initialize(IStoreListener l, ConfigurationBuilder b) { } }
}
namespace GoogleMobileAds.Api {
  public class InitializationStatus {} public class Reward {} public class AdRequest {}
  public class AdError { public string GetMessage() => ""; } public class LoadAdError : AdError {}
  public static class MobileAds { public static bool RaiseAdEventsOnUnityMainThread; public static void Initialize(Action<InitializationStatus> cb) { } }
  public class RewardedAd {
    public static void Load(string id, AdRequest r, Action<RewardedAd, LoadAdError> cb) { }
    public bool CanShowAd() => false; public void Show(Action<Reward> cb) { } public void Destroy() { }
    public event Action OnAdFullScreenContentClosed; public event Action<AdError> OnAdFullScreenContentFailed;
    void Silence(){ OnAdFullScreenContentClosed?.Invoke(); OnAdFullScreenContentFailed?.Invoke(null);} } }
namespace GoogleMobileAds.Ump.Api {
  public class FormError { public string Message; } public class ConsentRequestParameters {}
  public static class ConsentInformation { public static void Update(ConsentRequestParameters p, Action<FormError> cb) { } public static bool CanRequestAds() => true; }
  public static class ConsentForm { public static void LoadAndShowConsentFormIfRequired(Action<FormError> cb) { } } }
