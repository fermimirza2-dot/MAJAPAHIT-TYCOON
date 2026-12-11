using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Title screen shown once per app launch: the Majapahit Tycoon key art (its "Touch to Start" ribbon is part of the art)
/// over the live game. Any tap fades it out; the HUD, offline popup and FTUE are already running underneath.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class SplashTitleController : MonoBehaviour
{
    public Image backgroundImage;
    public Button touchToStartButton;
    public float fadeDuration = 0.45f;
    [Tooltip("Skip the title screen in the Editor to speed up iteration.")]
    public bool skipInEditor = false;

    private static bool shownThisLaunch;
    private CanvasGroup group;
    private float fadeElapsed = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => shownThisLaunch = false;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        Sprite art = MajapahitArtDatabase.SplashBackground();
        bool skip = shownThisLaunch || art == null || (skipInEditor && Application.isEditor);
        if (skip)
        {
            gameObject.SetActive(false);
            return;
        }

        shownThisLaunch = true;
        if (backgroundImage != null)
        {
            backgroundImage.sprite = art;
            backgroundImage.preserveAspect = false;
            backgroundImage.enabled = true;
        }
        if (touchToStartButton != null) touchToStartButton.onClick.AddListener(Dismiss);
        group.alpha = 1f;
        group.blocksRaycasts = true;
        enabled = false;   // no per-frame work until the fade starts
    }

    void OnDestroy()
    {
        if (touchToStartButton != null) touchToStartButton.onClick.RemoveListener(Dismiss);
    }

    public bool IsShowing => gameObject.activeSelf;

    public void Dismiss()
    {
        if (fadeElapsed >= 0f) return;
        fadeElapsed = 0f;
        group.blocksRaycasts = false;
        enabled = true;
    }

    void Update() => Tick(Time.unscaledDeltaTime);

    /// <summary>Advances the fade (public for tests).</summary>
    public void Tick(float dt)
    {
        if (fadeElapsed < 0f) return;
        fadeElapsed += dt;
        float t = fadeDuration > 0f ? fadeElapsed / fadeDuration : 1f;
        group.alpha = 1f - Mathf.Clamp01(t);
        if (t >= 1f) gameObject.SetActive(false);
    }
}
