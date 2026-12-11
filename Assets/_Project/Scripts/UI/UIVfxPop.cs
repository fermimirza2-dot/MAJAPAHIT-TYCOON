using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen-space effect pop for panels (forge sparks on the anvil, Ascension radiance, decree completion).
/// Sits hidden on an Image; Play() swaps the sprite, scales it in and fades it out using unscaled time,
/// and the component disables its own Update once the effect ends.
/// </summary>
[RequireComponent(typeof(Image))]
public class UIVfxPop : MonoBehaviour
{
    public float duration = 0.7f;
    public float startScale = 0.55f;
    public float peakScale = 1.1f;

    private Image image;
    private RectTransform rect;
    private float elapsed;

    void Awake()
    {
        image = GetComponent<Image>();
        rect = (RectTransform)transform;
        image.raycastTarget = false;
        image.preserveAspect = true;
        Hide();
    }

    /// <summary>Plays the effect from the art database. Does nothing if the sprite is missing.</summary>
    public void Play(SkillVfx vfx)
    {
        if (image == null) Awake();
        Sprite sprite = MajapahitArtDatabase.Vfx(vfx);
        if (sprite == null) return;
        image.sprite = sprite;
        image.enabled = true;
        elapsed = 0f;
        rect.localScale = Vector3.one * startScale;
        SetAlpha(1f);
        enabled = true;
    }

    public bool IsPlaying => enabled && image != null && image.enabled;

    void Update()
    {
        Tick(Time.unscaledDeltaTime);
    }

    /// <summary>Advances the pop (public for tests).</summary>
    public void Tick(float dt)
    {
        elapsed += dt;
        float t = duration > 0f ? elapsed / duration : 1f;
        if (t >= 1f) { Hide(); return; }
        float s = t < 0.25f ? Mathf.Lerp(startScale, peakScale, t / 0.25f) : peakScale;
        rect.localScale = Vector3.one * s;
        SetAlpha(t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f);
    }

    private void Hide()
    {
        if (image != null) image.enabled = false;
        enabled = false;
    }

    private void SetAlpha(float a)
    {
        Color c = image.color;
        c.a = a;
        image.color = c;
    }
}
