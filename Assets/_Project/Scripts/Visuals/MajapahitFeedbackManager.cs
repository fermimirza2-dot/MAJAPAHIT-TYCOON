using UnityEngine;
using System.Collections;

/// <summary>
/// Lightweight "juice" layer: one-shot SFX and a full-screen flash in reaction to Core events.
/// Every clip and the flash overlay are optional; missing references are skipped silently,
/// so the game runs before any .wav/.ogg asset is assigned.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MajapahitFeedbackManager : MonoBehaviour
{
    public static MajapahitFeedbackManager Instance;

    [Header("Besalen Forge")]
    public AudioClip anvilHammerClip;
    public AudioClip upgradeSuccessClip;
    public AudioClip upgradeFailClip;

    [Header("Region Bosses")]
    public AudioClip bossRoarClip;
    public AudioClip victoryFanfareClip;
    public AudioClip raidFailedClip;

    [Header("Trowulan Town")]
    public AudioClip constructionChimeClip;

    [Header("Mix")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Tooltip("Minimum seconds between two plays of the same clip (prevents stacking on rapid events such as Auto-Forge).")]
    public float sameClipCooldown = 0.08f;
    public bool sfxEnabled = true;

    [Header("Screen Flash (optional)")]
    [Tooltip("A full-screen UI Image inside a CanvasGroup (alpha 0, no raycasts).")]
    public CanvasGroup flashOverlay;
    public float flashPeakAlpha = 0.35f;
    public float flashDuration = 0.18f;

    private AudioSource sfxSource;
    private AudioClip lastClip;
    private float lastClipTime = -10f;
    private Coroutine flashRoutine;

    private BlacksmithManager subscribedBlacksmith;
    private RegionBossManager subscribedBosses;
    private TownUpgradeManager subscribedTown;

    void Awake()
    {
        Instance = this;
        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        if (flashOverlay != null)
        {
            flashOverlay.alpha = 0f;
            flashOverlay.blocksRaycasts = false;
            flashOverlay.interactable = false;
        }
    }

    void Start()
    {
        subscribedBlacksmith = BlacksmithManager.Instance;
        if (subscribedBlacksmith != null)
        {
            subscribedBlacksmith.OnItemCrafted += HandleItemCrafted;
            subscribedBlacksmith.OnItemUpgraded += HandleItemUpgraded;
        }

        subscribedBosses = RegionBossManager.Instance;
        if (subscribedBosses != null)
        {
            subscribedBosses.OnBossSpawned += HandleBossSpawned;
            subscribedBosses.OnBossDefeated += HandleBossDefeated;
            subscribedBosses.OnBossRaidFailed += HandleRaidFailed;
        }

        subscribedTown = TownUpgradeManager.Instance;
        if (subscribedTown != null) subscribedTown.OnBuildingUpgraded += HandleBuildingUpgraded;
    }

    void OnDestroy()
    {
        if (subscribedBlacksmith != null)
        {
            subscribedBlacksmith.OnItemCrafted -= HandleItemCrafted;
            subscribedBlacksmith.OnItemUpgraded -= HandleItemUpgraded;
        }
        if (subscribedBosses != null)
        {
            subscribedBosses.OnBossSpawned -= HandleBossSpawned;
            subscribedBosses.OnBossDefeated -= HandleBossDefeated;
            subscribedBosses.OnBossRaidFailed -= HandleRaidFailed;
        }
        if (subscribedTown != null) subscribedTown.OnBuildingUpgraded -= HandleBuildingUpgraded;
    }

    // ------------------------------------------------------------------ Event handlers

    private void HandleItemCrafted(EquipmentItem item)
    {
        PlaySfx(anvilHammerClip);
        if (item != null && item.rarity >= ItemRarity.Epic) Flash(new Color(1f, 0.85f, 0.3f));
    }

    private void HandleItemUpgraded(EquipmentItem item, bool success, string message)
    {
        PlaySfx(anvilHammerClip);
        PlaySfx(success ? upgradeSuccessClip : upgradeFailClip);
        if (success) Flash(Color.white);
    }

    private void HandleBossSpawned(RegionBossData boss)
    {
        PlaySfx(bossRoarClip);
        Flash(new Color(0.9f, 0.15f, 0.1f));
    }

    private void HandleBossDefeated(RegionBossData boss, EquipmentBlueprint blueprint)
    {
        PlaySfx(victoryFanfareClip);
        Flash(new Color(1f, 0.85f, 0.3f));
    }

    private void HandleRaidFailed(RegionBossData boss) => PlaySfx(raidFailedClip);

    private void HandleBuildingUpgraded(TownBuildingData building) => PlaySfx(constructionChimeClip);

    // ------------------------------------------------------------------ Playback

    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (!sfxEnabled || clip == null || sfxSource == null) return;
        if (clip == lastClip && Time.unscaledTime - lastClipTime < sameClipCooldown) return;

        lastClip = clip;
        lastClipTime = Time.unscaledTime;
        sfxSource.PlayOneShot(clip, masterVolume * volumeScale);
    }

    public void Flash(Color color)
    {
        if (flashOverlay == null || !isActiveAndEnabled) return;

        UnityEngine.UI.Graphic graphic = flashOverlay.GetComponent<UnityEngine.UI.Graphic>();
        if (graphic != null) graphic.color = new Color(color.r, color.g, color.b, 1f);

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        float half = Mathf.Max(0.01f, flashDuration * 0.5f);
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            flashOverlay.alpha = Mathf.Lerp(0f, flashPeakAlpha, t / half);
            yield return null;
        }
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            flashOverlay.alpha = Mathf.Lerp(flashPeakAlpha, 0f, t / half);
            yield return null;
        }
        flashOverlay.alpha = 0f;
        flashRoutine = null;
    }
}
