using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Smoothly follows HeroAgent HP on a world-space Slider. Zero per-frame allocations:
/// it only writes Slider.value / Image.color when they actually change.
/// </summary>
public class HeroWorldHealthBar : MonoBehaviour
{
    public HeroAgent hero;
    public Slider slider;
    public Image fillImage;

    [Tooltip("How fast the bar catches up with the real HP ratio (units per second).")]
    public float smoothSpeed = 2.5f;

    public Color healthyColor = new Color(0.25f, 0.9f, 0.35f);
    public Color woundedColor = new Color(1f, 0.75f, 0.2f);
    public Color criticalColor = new Color(1f, 0.3f, 0.25f);

    private float displayedRatio = 1f;
    private int lastColorBand = -1;

    void Awake()
    {
        if (hero == null) hero = GetComponentInParent<HeroAgent>();
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = false;
        }
    }

    void OnEnable()
    {
        // Snap instead of animating when the bar becomes visible (e.g. after a zone teleport).
        if (hero != null) displayedRatio = hero.HealthRatio;
        ApplyValue(true);
    }

    void LateUpdate()
    {
        if (hero == null || slider == null) return;

        float target = hero.HealthRatio;
        if (Mathf.Approximately(displayedRatio, target)) return;

        displayedRatio = Mathf.MoveTowards(displayedRatio, target, smoothSpeed * Time.deltaTime);
        ApplyValue(false);
    }

    private void ApplyValue(bool force)
    {
        if (slider == null) return;
        slider.value = displayedRatio;

        if (fillImage == null) return;
        int band = displayedRatio > 0.6f ? 0 : (displayedRatio > 0.25f ? 1 : 2);
        if (!force && band == lastColorBand) return;

        lastColorBand = band;
        fillImage.color = band == 0 ? healthyColor : (band == 1 ? woundedColor : criticalColor);
    }
}
