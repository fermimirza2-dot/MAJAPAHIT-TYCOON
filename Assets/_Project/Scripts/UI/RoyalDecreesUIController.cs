using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>Royal Decrees panel: 5 daily bounties, the 5/5 chest, Pasar Bubat Hot Demand and the Wandering Spice Merchant.</summary>
public class RoyalDecreesUIController : MonoBehaviour
{
    public TMP_Text headerText;
    public UIRowWidget[] decreeRows = new UIRowWidget[RoyalDecreeQuestManager.DAILY_DECREE_COUNT];
    public Button chestButton;
    public TMP_Text chestButtonLabel;
    public TMP_Text chestStatusText;

    public TMP_Text merchantStatusText;
    public UIRowWidget[] merchantRows = new UIRowWidget[RoyalDecreeQuestManager.MERCHANT_OFFER_COUNT];

    private RoyalDecreeQuestManager decrees;
    private TownShopManager shop;
    private int lastCountdownSecond = -1;

    void OnEnable()
    {
        decrees = RoyalDecreeQuestManager.Instance;
        shop = TownShopManager.Instance;
        if (decrees != null)
        {
            decrees.OnDecreesChanged += RefreshDecrees;
            decrees.OnMerchantChanged += RefreshMerchant;
            decrees.RefreshMerchant(DateTime.UtcNow);
        }
        if (shop != null) shop.OnHotDemandChanged += HandleHotDemandChanged;

        if (chestButton != null)
        {
            chestButton.onClick.RemoveAllListeners();
            chestButton.onClick.AddListener(() => { if (decrees != null) decrees.TryClaimDailyChest(); });
        }

        lastCountdownSecond = -1;
        RefreshDecrees();
        RefreshMerchant();
    }

    void OnDisable()
    {
        if (decrees != null)
        {
            decrees.OnDecreesChanged -= RefreshDecrees;
            decrees.OnMerchantChanged -= RefreshMerchant;
        }
        if (shop != null) shop.OnHotDemandChanged -= HandleHotDemandChanged;
        decrees = null;
        shop = null;
    }

    void Update()
    {
        // Countdown labels: rebuilt once per second while the panel is open.
        int second = (int)Time.unscaledTime;
        if (second == lastCountdownSecond) return;
        lastCountdownSecond = second;
        RefreshHeader();
        RefreshMerchantStatus();
    }

    private void HandleHotDemandChanged(EquipSlot slot) => RefreshHeader();

    private void RefreshHeader()
    {
        if (headerText == null) return;
        DateTime now = DateTime.UtcNow;
        TimeSpan untilReset = now.Date.AddDays(1) - now;
        string hot = shop != null ? shop.hotDemandSlot.ToString() : "-";
        headerText.text = $"New Decrees in {(int)untilReset.TotalHours:00}:{untilReset.Minutes:00}:{untilReset.Seconds:00}   |   Pasar Bubat Hot Demand: <color=#FFB347>{hot}s (+50%)</color>";
    }

    private void RefreshDecrees()
    {
        if (decrees == null) return;

        for (int i = 0; i < decreeRows.Length; i++)
        {
            UIRowWidget row = decreeRows[i];
            if (row == null) continue;

            if (i >= decrees.activeDecrees.Count)
            {
                row.gameObject.SetActive(false);
                continue;
            }

            row.gameObject.SetActive(true);
            DailyDecreeSaveData d = decrees.activeDecrees[i];
            bool done = d.progress >= d.target;
            row.SetTexts(RoyalDecreeQuestManager.GetDecreeTitle(d),
                $"{NumberFormatter.FormatCompact(d.progress)} / {NumberFormatter.FormatCompact(d.target)}",
                "Reward: " + RoyalDecreeQuestManager.GetRewardText(d.rewardGold, d.rewardDust, d.rewardCharms));
            row.SetProgress((float)d.progress / Mathf.Max(1, d.target));
            row.SetIcon(MajapahitArtDatabase.Decree(d.type));

            int index = i;
            row.SetPrimary(d.claimed ? "Claimed" : (done ? "Claim" : "In Progress"), done && !d.claimed, () => decrees.TryClaimDecree(index));
            row.SetSecondary(null, false, null);
        }

        int claimed = decrees.ClaimedCount;
        if (chestStatusText != null)
            chestStatusText.text = decrees.chestClaimed ? "Royal Treasure Chest opened. Return tomorrow for new decrees!" : $"Royal Treasure Chest: {claimed}/{RoyalDecreeQuestManager.DAILY_DECREE_COUNT} decrees claimed";
        if (chestButton != null) chestButton.interactable = decrees.CanClaimChest;
        if (chestButtonLabel != null) chestButtonLabel.text = decrees.chestClaimed ? "Opened" : "Open Chest";

        RefreshHeader();
    }

    private void RefreshMerchantStatus()
    {
        if (merchantStatusText == null) return;
        bool open;
        double seconds = RoyalDecreeQuestManager.GetMerchantSecondsUntilChange(out open);
        TimeSpan t = TimeSpan.FromSeconds(Math.Max(0.0, seconds));
        merchantStatusText.text = open
            ? $"Wandering Spice Merchant is here! Leaves in {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}"
            : $"The Spice Merchant returns in {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    private void RefreshMerchant()
    {
        RefreshMerchantStatus();
        if (decrees == null) return;

        for (int i = 0; i < merchantRows.Length; i++)
        {
            UIRowWidget row = merchantRows[i];
            if (row == null) continue;

            bool hasOffer = decrees.IsMerchantOpen && i < decrees.merchantOffers.Count;
            row.gameObject.SetActive(hasOffer);
            if (!hasOffer) continue;

            MerchantOffer offer = decrees.merchantOffers[i];
            bool sold = decrees.merchantPurchased[i];
            row.SetTexts(offer.title,
                $"<s>{NumberFormatter.FormatCompact(offer.originalPrice)}</s>  {NumberFormatter.FormatCompact(offer.price)} Gobog  (-{(int)(RoyalDecreeQuestManager.MERCHANT_DISCOUNT * 100)}%)",
                sold ? "Sold out" : "");
            row.SetProgress(-1f);
            row.SetIcon(MajapahitArtDatabase.MerchantOfferIcon(offer));

            int index = i;
            row.SetPrimary(sold ? "Sold" : "Buy", !sold, () =>
            {
                if (!decrees.TryBuyMerchantOfferWithGobog(index)) Toast("Not enough Gobog for this deal!");
            });
            row.SetSecondary(decrees.merchantAdUsed ? "Bonus Used" : "Free (Bonus)", !sold && !decrees.merchantAdUsed, () =>
            {
                decrees.TryBuyMerchantOfferWithAd(index, ok => { if (!ok) Toast("No reward video is available right now. Please try again later."); });
            });
        }
    }

    private static void Toast(string message)
    {
        if (GameHUDController.Instance != null) GameHUDController.Instance.ShowToast(message);
    }
}
