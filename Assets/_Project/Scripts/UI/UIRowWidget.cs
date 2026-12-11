using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

/// <summary>Generic list row (title / subtitle / detail / progress / up to two buttons). Used by Decrees, Merchant and Ascension panels.</summary>
public class UIRowWidget : MonoBehaviour
{
    public Image iconImage;
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public TMP_Text detailText;
    public Slider progressBar;
    public Button primaryButton;
    public TMP_Text primaryButtonLabel;
    public Button secondaryButton;
    public TMP_Text secondaryButtonLabel;

    public void SetTexts(string title, string subtitle, string detail)
    {
        if (titleText != null) titleText.text = title;
        if (subtitleText != null) subtitleText.text = subtitle;
        if (detailText != null) detailText.text = detail;
    }

    public void SetIcon(Sprite sprite) => UIArt.Set(iconImage, sprite);

    public void SetProgress(float ratio)
    {
        if (progressBar == null) return;
        progressBar.gameObject.SetActive(ratio >= 0f);
        if (ratio >= 0f) progressBar.value = Mathf.Clamp01(ratio);
    }

    public void SetPrimary(string label, bool interactable, UnityAction onClick)
    {
        SetButton(primaryButton, primaryButtonLabel, label, interactable, onClick);
    }

    public void SetSecondary(string label, bool interactable, UnityAction onClick)
    {
        SetButton(secondaryButton, secondaryButtonLabel, label, interactable, onClick);
    }

    private static void SetButton(Button button, TMP_Text labelText, string label, bool interactable, UnityAction onClick)
    {
        if (button == null) return;
        bool visible = label != null;
        button.gameObject.SetActive(visible);
        if (!visible) return;

        if (labelText != null) labelText.text = label;
        button.interactable = interactable;
        button.onClick.RemoveAllListeners();
        if (onClick != null) button.onClick.AddListener(onClick);
    }
}
