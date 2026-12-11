using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Sumpah Palapa panel: Surya Seals, run stats, Ascend (with confirmation) and the 4-node permanent tech tree.</summary>
public class AscensionUIController : MonoBehaviour
{
    public TMP_Text sealsText;
    public TMP_Text runStatsText;
    public Button ascendButton;
    public TMP_Text ascendButtonLabel;

    [Header("Confirmation")]
    public GameObject confirmRoot;
    public TMP_Text confirmText;
    public Button confirmYesButton;
    public Button confirmNoButton;

    public UIRowWidget[] nodeRows = new UIRowWidget[4];
    [Tooltip("Ascension radiance played when the oath is sworn (Phase 8 art).")]
    public UIVfxPop ascensionVfx;

    private SumpahPalapaPrestigeManager prestige;

    void OnEnable()
    {
        prestige = SumpahPalapaPrestigeManager.Instance;
        if (prestige != null)
        {
            prestige.OnAscended += HandleAscended;
            prestige.OnNodeUpgraded += HandleNodeUpgraded;
            prestige.OnAscensionUnlocked += Refresh;
        }

        Bind(ascendButton, ShowConfirm);
        Bind(confirmNoButton, HideConfirm);
        Bind(confirmYesButton, ConfirmAscend);
        HideConfirm();
        Refresh();
    }

    void OnDisable()
    {
        if (prestige != null)
        {
            prestige.OnAscended -= HandleAscended;
            prestige.OnNodeUpgraded -= HandleNodeUpgraded;
            prestige.OnAscensionUnlocked -= Refresh;
        }
        prestige = null;
    }

    private static void Bind(Button b, UnityEngine.Events.UnityAction a)
    {
        if (b == null) return;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(a);
    }

    private void HandleAscended(int seals)
    {
        if (ascensionVfx != null) ascensionVfx.Play(SkillVfx.AscensionRadiance);
        Refresh();
    }
    private void HandleNodeUpgraded(PrestigeNode node, int rank) => Refresh();

    public void Refresh()
    {
        if (prestige == null) return;

        if (sealsText != null) sealsText.text = $"Surya Seals: <b>{prestige.suryaSeals}</b>   |   Ascensions: {prestige.totalAscensions}";

        if (runStatsText != null)
        {
            string unlock = prestige.CanAscend
                ? $"<color=#7CFC9A>Sumpah Palapa is ready!</color> You will gain <b>{prestige.PreviewSeals()}</b> Surya Seals."
                : $"Defeat a Tier {SumpahPalapaPrestigeManager.ASCENSION_UNLOCK_TIER}+ Region Boss (e.g. Hyang Agni) to swear the Sumpah Palapa.";
            runStatsText.text = $"This campaign: {NumberFormatter.FormatCompact(prestige.runTaxEarned)} Gobog tax collected  |  Highest boss: T{prestige.runHighestBossTier}\n{unlock}";
        }

        if (ascendButton != null) ascendButton.interactable = prestige.CanAscend;
        if (ascendButtonLabel != null) ascendButtonLabel.text = prestige.CanAscend ? $"Ascend (+{prestige.PreviewSeals()} Seals)" : "Locked";

        for (int i = 0; i < nodeRows.Length; i++)
        {
            UIRowWidget row = nodeRows[i];
            if (row == null) continue;

            PrestigeNode node = (PrestigeNode)i;
            int rank = prestige.nodeRanks[i];
            int max = SumpahPalapaPrestigeManager.MaxRanks[i];
            bool maxed = rank >= max;
            int cost = SumpahPalapaPrestigeManager.GetNodeCost(node, rank);

            row.SetTexts(SumpahPalapaPrestigeManager.NodeNames[i],
                SumpahPalapaPrestigeManager.NodeDescriptions[i],
                $"Rank {rank}/{max}");
            row.SetProgress((float)rank / max);
            row.SetIcon(MajapahitArtDatabase.PrestigeNodeIcon(node));
            row.SetPrimary(maxed ? "MAX" : $"Upgrade ({cost} Seals)", !maxed && prestige.suryaSeals >= cost, () =>
            {
                if (prestige != null) prestige.TryUpgradeNode(node);
            });
            row.SetSecondary(null, false, null);
        }
    }

    private void ShowConfirm()
    {
        if (prestige == null || !prestige.CanAscend || confirmRoot == null) return;
        if (confirmText != null)
        {
            confirmText.text =
                $"Swear the Sumpah Palapa?\n\nYou gain <b>{prestige.PreviewSeals()} Surya Seals</b>.\n\n" +
                "<color=#FF8C69>Resets:</color> Gobog, Monster Materials, all Trowulan building levels and Region Boss progress.\n" +
                "<color=#7CFC9A>Kept:</color> heroes, equipment, Pamor Dust, Rajah Charms, Blueprints and purchases.";
        }
        confirmRoot.SetActive(true);
    }

    private void HideConfirm()
    {
        if (confirmRoot != null) confirmRoot.SetActive(false);
    }

    private void ConfirmAscend()
    {
        HideConfirm();
        if (prestige == null) return;
        int gained = prestige.Ascend();
        if (gained > 0 && GameHUDController.Instance != null)
            GameHUDController.Instance.ShowToast($"Sumpah Palapa sworn! +{gained} Surya Seals. A new campaign begins.");
    }
}
