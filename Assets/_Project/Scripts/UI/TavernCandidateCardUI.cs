using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Text;

public class TavernCandidateCardUI : MonoBehaviour
{
    public Image gradeBorderImage;
    [Tooltip("Optional ornate grade frame drawn over the card (Phase 8 art). Falls back to the tinted border.")]
    public Image gradeFrameImage;
    public Image jobPortraitImage;
    public TMP_Text heroNameText;
    public TMP_Text jobAndGradeText;
    public TMP_Text baseStatsText;
    public TMP_Text traitsDescriptionText;
    public Button hireButton;
    public TMP_Text hireCostText;

    private HeroCandidate candidateData;
    private Action<HeroCandidate> onHireCallback;

    public void Setup(HeroCandidate data, bool isRosterFull, Action<HeroCandidate> hireCallback)
    {
        candidateData = data;
        onHireCallback = hireCallback;

        if (heroNameText != null) heroNameText.text = data.heroName;
        UIArt.Set(jobPortraitImage, MajapahitArtDatabase.Hero(data.job));
        if (jobAndGradeText != null) jobAndGradeText.text = $"[{data.grade}] {data.job}";
        if (baseStatsText != null)
            baseStatsText.text = $"HP: {NumberFormatter.FormatCompact((long)data.baseHP)}  |  ATK: {NumberFormatter.FormatCompact((long)data.baseAttack)}";

        if (traitsDescriptionText != null)
        {
            if (data.traits.Count == 0)
            {
                traitsDescriptionText.text = "No special traits";
            }
            else
            {
                StringBuilder sb = new StringBuilder(128);
                for (int i = 0; i < data.traits.Count; i++)
                {
                    if (i > 0) sb.Append('\n');
                    sb.Append("• <b>").Append(data.traits[i].traitName).Append("</b>: ").Append(data.traits[i].description);
                }
                traitsDescriptionText.text = sb.ToString();
            }
        }

        if (gradeBorderImage != null)
        {
            switch (data.grade)
            {
                case HeroGrade.Legendary: gradeBorderImage.color = new Color(1f, 0.8f, 0.15f); break;
                case HeroGrade.Heroic: gradeBorderImage.color = new Color(0.75f, 0.3f, 0.95f); break;
                case HeroGrade.Rare: gradeBorderImage.color = new Color(0.25f, 0.65f, 1f); break;
                default: gradeBorderImage.color = new Color(0.65f, 0.65f, 0.65f); break;
            }
        }

        Sprite frame = MajapahitArtDatabase.HeroFrame(data.grade);
        UIArt.Set(gradeFrameImage, frame, false);
        if (gradeBorderImage != null && frame != null) gradeBorderImage.color = new Color(0f, 0f, 0f, 0f); // the frame replaces the flat border

        bool canAfford = GuildEconomyManager.Instance != null && GuildEconomyManager.Instance.guildTreasuryGold >= data.hireCost;
        if (hireCostText != null)
            hireCostText.text = isRosterFull ? "Pendopo Full" : $"{NumberFormatter.FormatCompact(data.hireCost)} Gobog";

        if (hireButton != null)
        {
            hireButton.interactable = !isRosterFull && canAfford;
            hireButton.onClick.RemoveAllListeners();
            hireButton.onClick.AddListener(() => onHireCallback?.Invoke(candidateData));
        }
    }
}
