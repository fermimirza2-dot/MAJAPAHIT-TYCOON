using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TavernUIController : MonoBehaviour
{
    public Transform candidatesContainer;
    public TavernCandidateCardUI candidateCardPrefab;

    public TMP_Text rosterCapacityHeaderText;
    public TMP_Text autoRefreshTimerText;
    public Button manualRefreshGoldButton;
    public TMP_Text manualRefreshCostText;
    public Button premiumSummonButton;

    private TavernRecruitmentManager subscribedTavern;
    private int lastShownSeconds = -1;

    void OnEnable()
    {
        subscribedTavern = TavernRecruitmentManager.Instance;
        if (subscribedTavern != null)
        {
            subscribedTavern.OnCandidatesRefreshed += PopulateCandidates;
            PopulateCandidates(subscribedTavern.currentCandidates);
        }
        lastShownSeconds = -1;
        SetupButtons();
    }

    void OnDisable()
    {
        if (subscribedTavern != null) subscribedTavern.OnCandidatesRefreshed -= PopulateCandidates;
        subscribedTavern = null;
    }

    void Update()
    {
        if (subscribedTavern == null || autoRefreshTimerText == null) return;

        int remaining = Mathf.CeilToInt(subscribedTavern.GetRemainingRefreshTime());
        if (remaining == lastShownSeconds) return; // rebuild the label once per second, not every frame
        lastShownSeconds = remaining;
        autoRefreshTimerText.text = $"Next Free Caravan: {remaining / 60:00}:{remaining % 60:00}";
    }

    private void SetupButtons()
    {
        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        if (tavern == null) return;

        if (manualRefreshGoldButton != null)
        {
            if (manualRefreshCostText != null) manualRefreshCostText.text = $"Refresh ({tavern.manualRefreshGoldCost} Gobog)";
            manualRefreshGoldButton.onClick.RemoveAllListeners();
            manualRefreshGoldButton.onClick.AddListener(() =>
            {
                if (!tavern.TryManualRefresh(false)) Toast("Not enough Gobog to refresh the Pendopo!");
            });
        }

        if (premiumSummonButton != null)
        {
            premiumSummonButton.onClick.RemoveAllListeners();
            premiumSummonButton.onClick.AddListener(() =>
            {
                MonetizationAndIAPManager iap = MonetizationAndIAPManager.Instance;
                if (iap == null) return;
                iap.RequestRewardedBonus(() =>
                {
                    tavern.TryManualRefresh(true);
                    Toast("A Royal Caravan arrives bearing rare warriors!");
                },
                () => Toast("No reward video is available right now. Please try again later."));
            });
        }
    }

    private void PopulateCandidates(List<HeroCandidate> candidates)
    {
        if (candidatesContainer == null || candidateCardPrefab == null) return;
        for (int i = candidatesContainer.childCount - 1; i >= 0; i--) Destroy(candidatesContainer.GetChild(i).gameObject);

        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        int hiredCount = tavern.hiredHeroes.Count;
        int maxCap = tavern.GetRosterCapacity();
        bool isFull = hiredCount >= maxCap;

        if (rosterCapacityHeaderText != null)
            rosterCapacityHeaderText.text = $"Pendopo Roster: {hiredCount} / {maxCap} Heroes";

        foreach (var cand in candidates)
        {
            TavernCandidateCardUI card = Instantiate(candidateCardPrefab, candidatesContainer);
            card.Setup(cand, isFull, OnHireClicked);
        }
    }

    private void OnHireClicked(HeroCandidate chosen)
    {
        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        WorldMapManager world = WorldMapManager.Instance;
        // FTUE recruit step: keep the new hero idle so the player deploys them on the World Map next.
        bool keepIdle = FTUETutorialController.Instance != null && FTUETutorialController.Instance.WantsIdleRecruits;
        string defaultZone = keepIdle || world == null ? "" : world.FindFirstZoneWithFreeSlot();

        HireResult result;
        HeroAgent newHero = tavern.HireCandidate(chosen.candidateId, defaultZone, out result);

        switch (result)
        {
            case HireResult.Success:
                Toast($"{newHero.heroName} ({newHero.job}) has joined the Majapahit Guild!");
                if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
                break;
            case HireResult.NotEnoughGobog:
                Toast("Not enough Gobog to hire this hero!");
                break;
            case HireResult.RosterFull:
                Toast("The Pendopo is full! Upgrade the Grand Pendopo to house more heroes.");
                break;
            case HireResult.MissingHeroPrefab:
                Toast("Hero prefab is missing. Run 'Majapahit Tycoon/2. Build 2.5D Prefabs'.");
                break;
            default:
                Toast("That candidate has already left the Pendopo.");
                break;
        }
    }

    private static void Toast(string message)
    {
        if (GameHUDController.Instance != null) GameHUDController.Instance.ShowToast(message);
    }
}
