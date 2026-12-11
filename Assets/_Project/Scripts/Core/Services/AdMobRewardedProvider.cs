#if GOOGLE_MOBILE_ADS
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using System;

/// <summary>
/// Google Mobile Ads (AdMob) rewarded-video bridge, plugin v8+ API.
/// Compiled only when GOOGLE_MOBILE_ADS is defined (set automatically by MajapahitSdkDefineSymbols when the plugin is installed).
///
/// Flow: UMP consent (GDPR/US states) → MobileAds.Initialize → preload one rewarded ad → show on request → preload the next.
/// Set your AdMob App ID in Assets > Google Mobile Ads > Settings before building.
/// </summary>
public class AdMobRewardedProvider : IRewardedAdProvider
{
    private const float MIN_RETRY_SECONDS = 5f;
    private const float MAX_RETRY_SECONDS = 120f;

    private readonly string adUnitId;
    private RewardedAd rewardedAd;
    private bool sdkReady;
    private bool sdkInitStarted;
    private bool isLoading;
    private float retryDelay = MIN_RETRY_SECONDS;
    private float nextRetryTime;

    private Action<bool> pendingCallback;
    private bool rewardEarned;

    public AdMobRewardedProvider(string adUnitId)
    {
        this.adUnitId = adUnitId;
    }

    public bool IsAdReady
    {
        get
        {
            bool ready = rewardedAd != null && rewardedAd.CanShowAd();
            // Lazy retry: no MonoBehaviour/coroutine needed for backoff.
            if (!ready && sdkReady && !isLoading && Time.realtimeSinceStartup >= nextRetryTime) LoadAd();
            return ready;
        }
    }

    public void Initialize()
    {
        // All ad callbacks are delivered on the Unity main thread (safe to touch game state).
        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        ConsentRequestParameters request = new ConsentRequestParameters();
        ConsentInformation.Update(request, updateError =>
        {
            if (updateError != null) Debug.LogWarning($"[Majapahit Tycoon] Consent update failed: {updateError.Message}");

            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (formError != null) Debug.LogWarning($"[Majapahit Tycoon] Consent form error: {formError.Message}");
                if (ConsentInformation.CanRequestAds()) InitializeSdk();
            });
        });

        // Returning players who already consented can start immediately.
        if (ConsentInformation.CanRequestAds()) InitializeSdk();
    }

    private void InitializeSdk()
    {
        if (sdkInitStarted) return;
        sdkInitStarted = true;
        MobileAds.Initialize(status =>
        {
            sdkReady = true;
            LoadAd();
        });
    }

    private void LoadAd()
    {
        if (isLoading || string.IsNullOrEmpty(adUnitId)) return;
        isLoading = true;

        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
        }

        RewardedAd.Load(adUnitId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            isLoading = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning($"[Majapahit Tycoon] Rewarded ad failed to load: {(error != null ? error.GetMessage() : "null ad")}");
                nextRetryTime = Time.realtimeSinceStartup + retryDelay;
                retryDelay = Mathf.Min(retryDelay * 2f, MAX_RETRY_SECONDS);
                return;
            }

            retryDelay = MIN_RETRY_SECONDS;
            rewardedAd = ad;
            ad.OnAdFullScreenContentClosed += HandleAdClosed;
            ad.OnAdFullScreenContentFailed += HandleAdFailed;
        });
    }

    public void ShowRewardedAd(Action<bool> onComplete)
    {
        if (!IsAdReady)
        {
            onComplete?.Invoke(false);
            return;
        }

        pendingCallback = onComplete;
        rewardEarned = false;
        rewardedAd.Show(reward => rewardEarned = true);
    }

    private void HandleAdClosed()
    {
        Finish(rewardEarned);
    }

    private void HandleAdFailed(AdError error)
    {
        Debug.LogWarning($"[Majapahit Tycoon] Rewarded ad failed to show: {error.GetMessage()}");
        Finish(false);
    }

    private void Finish(bool earned)
    {
        Action<bool> callback = pendingCallback;
        pendingCallback = null;
        rewardEarned = false;
        callback?.Invoke(earned);
        LoadAd(); // preload the next one
    }
}
#endif
