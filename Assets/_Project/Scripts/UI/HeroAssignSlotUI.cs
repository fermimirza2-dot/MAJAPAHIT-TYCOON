using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class HeroAssignSlotUI : MonoBehaviour
{
    public TMP_Text heroNameAndJobText;
    public TMP_Text heroCPText;
    public TMP_Text currentAssignmentText;
    public Button toggleAssignButton;
    public TMP_Text actionButtonLabel;
    public Image buttonBackground;
    public Image heroPortraitImage;

    private HeroAgent targetHero;
    private Action<HeroAgent> onToggleAction;

    public void Setup(HeroAgent hero, string assignedZoneName, bool isInSelectedZone, Action<HeroAgent> callback)
    {
        targetHero = hero;
        onToggleAction = callback;

        UIArt.Set(heroPortraitImage, MajapahitArtDatabase.Hero(hero.job));
        if (heroNameAndJobText != null) heroNameAndJobText.text = $"{hero.heroName} [{hero.job}] Lv.{hero.level}";
        if (heroCPText != null) heroCPText.text = $"CP: {NumberFormatter.FormatCompact(hero.CalculateCombatPower())}";

        if (isInSelectedZone)
        {
            if (currentAssignmentText != null)
            {
                currentAssignmentText.text = hero.IsKnockedOut ? "Recovering in Trowulan" : "Active in This Region";
                currentAssignmentText.color = hero.IsKnockedOut ? new Color(1f, 0.6f, 0.3f) : Color.green;
            }
            if (actionButtonLabel != null) actionButtonLabel.text = "Recall";
            if (buttonBackground) buttonBackground.color = new Color(0.8f, 0.3f, 0.3f);
        }
        else
        {
            if (currentAssignmentText != null)
            {
                currentAssignmentText.text = string.IsNullOrEmpty(assignedZoneName) ? "Idle in Trowulan" : $"At: {assignedZoneName}";
                currentAssignmentText.color = Color.gray;
            }
            if (actionButtonLabel != null) actionButtonLabel.text = "Deploy";
            if (buttonBackground) buttonBackground.color = new Color(0.25f, 0.65f, 0.35f);
        }

        if (toggleAssignButton != null)
        {
            toggleAssignButton.onClick.RemoveAllListeners();
            toggleAssignButton.onClick.AddListener(() => onToggleAction?.Invoke(targetHero));
        }
    }
}
