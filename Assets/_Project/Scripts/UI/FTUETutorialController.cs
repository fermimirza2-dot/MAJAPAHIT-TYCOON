using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lightweight 5-step new-player guide: a non-blocking banner plus a bobbing pointer over the relevant button.
/// State is persisted in SaveAndOfflineManager.tutorial (Core never references UI). Existing saves skip it.
/// Steps advance from Core events only; nothing is polled per frame except the pointer's bob animation.
/// </summary>
public class FTUETutorialController : MonoBehaviour
{
    public const int STEP_COUNT = 5;
    public const int REWARD_GOBOG = 200;
    public const int REWARD_RAJAH_CHARMS = 1;
    public const string STARTER_ZONE_ID = "zone_t1";
    public const int SQUAD_SIZE_GOAL = 3;

    private enum Step { CollectTax = 0, CraftWeapon = 1, RecruitHero = 2, FormSquad = 3, DefeatFirstBoss = 4 }

    private static readonly string[] StepTexts =
    {
        "Your starter squad is hunting in Alas Trik. Watch them fight and collect your first Guild Tax!",
        "Open the Besalen Forge and craft 1 Weapon.",
        "Open the Pendopo Tavern and recruit 1 new Hero.",
        "Open the World Map and deploy your new Hero to Alas Trik to form a 3-hero squad.",
        "Fill the Boss Summon Gauge, then summon and defeat Buto Ijo to earn your first Blueprint!"
    };

    /// <summary>Which town NPC presents each step (Saudagar talks tax, the Empu the forge, the Patih everything military).</summary>
    private static readonly NpcPortrait[] StepHosts =
    {
        NpcPortrait.SaudagarPasar, NpcPortrait.EmpuBesalen, NpcPortrait.PatihTrowulan, NpcPortrait.PatihTrowulan, NpcPortrait.PatihTrowulan
    };

    public static NpcPortrait GetStepHost(int step) => StepHosts[Mathf.Clamp(step, 0, StepHosts.Length - 1)];

    public static FTUETutorialController Instance;

    [Header("Banner")]
    public GameObject bannerRoot;
    public TMP_Text stepTitleText;
    public TMP_Text stepBodyText;
    public Button skipButton;
    [Tooltip("Town NPC presenting the current step (Phase 8 art). Hidden when the art pack is missing.")]
    public Image npcPortraitImage;
    public TMP_Text npcNameText;

    [Header("Pointer")]
    public RectTransform pointer;
    [Tooltip("UI target for each step (Zone widget, Forge, Tavern, World Map, Summon Boss).")]
    public RectTransform[] stepTargets = new RectTransform[STEP_COUNT];
    public Vector2 pointerOffset = new Vector2(0f, 90f);
    public float pointerBobAmplitude = 14f;
    public float pointerBobSpeed = 4f;

    private TutorialSaveData state;
    private bool isActive;

    private GuildEconomyManager economy;
    private BlacksmithManager smith;
    private TavernRecruitmentManager tavern;
    private WorldMapManager world;
    private RegionBossManager bosses;

    /// <summary>During the recruit step, new hires stay idle in Trowulan so the player deploys them in step 4.</summary>
    public bool WantsIdleRecruits => isActive && state != null && state.currentStep == (int)Step.RecruitHero;

    public bool IsActive => isActive;

    void Awake()
    {
        Instance = this;
        SetVisible(false);
    }

    void Start()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(SkipTutorial);
        }

        SaveAndOfflineManager save = SaveAndOfflineManager.Instance;
        if (save == null) return;
        if (save.HasLoaded) Begin();
        else save.OnLoadCompleted += Begin;
    }

    void OnDestroy()
    {
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.OnLoadCompleted -= Begin;
        Unsubscribe();
    }

    void Update()
    {
        if (!isActive || pointer == null || state == null) return;
        RectTransform target = state.currentStep < stepTargets.Length ? stepTargets[state.currentStep] : null;
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            if (pointer.gameObject.activeSelf) pointer.gameObject.SetActive(false);
            return;
        }

        if (!pointer.gameObject.activeSelf) pointer.gameObject.SetActive(true);
        float bob = Mathf.Sin(Time.unscaledTime * pointerBobSpeed) * pointerBobAmplitude;
        // Offsets are in reference-resolution pixels; lossyScale converts them to screen space (CanvasScaler aware).
        float scale = target.lossyScale.y;
        pointer.position = target.position + new Vector3(pointerOffset.x * scale, (pointerOffset.y + bob) * scale, 0f);
    }

    // ------------------------------------------------------------------ Lifecycle

    private void Begin()
    {
        SaveAndOfflineManager save = SaveAndOfflineManager.Instance;
        state = save != null ? save.tutorial : null;
        if (state == null || state.isTutorialCompleted)
        {
            SetVisible(false);
            return;
        }

        state.currentStep = Mathf.Clamp(state.currentStep, 0, STEP_COUNT - 1);
        isActive = true;
        Subscribe();
        SetVisible(true);
        ShowCurrentStep();
        CheckConditionSteps();
    }

    private void Subscribe()
    {
        economy = GuildEconomyManager.Instance;
        if (economy != null) economy.OnTaxCollected += HandleTaxCollected;
        smith = BlacksmithManager.Instance;
        if (smith != null) smith.OnItemCrafted += HandleItemCrafted;
        tavern = TavernRecruitmentManager.Instance;
        if (tavern != null) tavern.OnHeroHired += HandleHeroHired;
        world = WorldMapManager.Instance;
        if (world != null) world.OnZoneRosterChanged += HandleRosterChanged;
        bosses = RegionBossManager.Instance;
        if (bosses != null) bosses.OnBossDefeated += HandleBossDefeated;
    }

    private void Unsubscribe()
    {
        if (economy != null) economy.OnTaxCollected -= HandleTaxCollected;
        if (smith != null) smith.OnItemCrafted -= HandleItemCrafted;
        if (tavern != null) tavern.OnHeroHired -= HandleHeroHired;
        if (world != null) world.OnZoneRosterChanged -= HandleRosterChanged;
        if (bosses != null) bosses.OnBossDefeated -= HandleBossDefeated;
        economy = null; smith = null; tavern = null; world = null; bosses = null;
    }

    // ------------------------------------------------------------------ Step events

    private void HandleTaxCollected(int gold) { if (IsStep(Step.CollectTax)) Advance(); }

    private void HandleItemCrafted(EquipmentItem item)
    {
        if (IsStep(Step.CraftWeapon) && item != null && item.slot == EquipSlot.Weapon) Advance();
    }

    private void HandleHeroHired(HeroAgent hero) { if (IsStep(Step.RecruitHero)) Advance(); }

    private void HandleRosterChanged(MapZoneData zone) => CheckConditionSteps();

    private void HandleBossDefeated(RegionBossData boss, EquipmentBlueprint bp)
    {
        if (IsStep(Step.DefeatFirstBoss) && boss != null && boss.targetZoneId == STARTER_ZONE_ID) CompleteTutorial(true);
    }

    /// <summary>Steps based on world state (squad size) are re-checked on entry and on roster changes.</summary>
    private void CheckConditionSteps()
    {
        if (!IsStep(Step.FormSquad) || WorldMapManager.Instance == null) return;
        MapZoneData starter = WorldMapManager.Instance.GetZone(STARTER_ZONE_ID);
        if (starter != null && starter.assignedHeroes.Count >= SQUAD_SIZE_GOAL) Advance();
    }

    private bool IsStep(Step step) => isActive && state != null && state.currentStep == (int)step;

    private void Advance()
    {
        state.currentStep++;
        if (state.currentStep >= STEP_COUNT)
        {
            CompleteTutorial(true);
            return;
        }
        ShowCurrentStep();
        CheckConditionSteps();
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private void CompleteTutorial(bool grantReward)
    {
        isActive = false;
        state.isTutorialCompleted = true;
        Unsubscribe();
        SetVisible(false);

        if (grantReward && GuildEconomyManager.Instance != null)
        {
            GuildEconomyManager.Instance.guildTreasuryGold += REWARD_GOBOG;
            GuildEconomyManager.Instance.protectionScrolls += REWARD_RAJAH_CHARMS;
            if (GameHUDController.Instance != null)
                GameHUDController.Instance.ShowToast($"Training complete, Mahapatih! +{REWARD_GOBOG} Gobog & +{REWARD_RAJAH_CHARMS} Rajah Charm.");
        }
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    public void SkipTutorial()
    {
        if (!isActive) return;
        CompleteTutorial(false);
    }

    // ------------------------------------------------------------------ View

    private void ShowCurrentStep()
    {
        int step = state.currentStep;
        if (stepTitleText != null) stepTitleText.text = $"Royal Training  {step + 1}/{STEP_COUNT}";
        if (stepBodyText != null) stepBodyText.text = StepTexts[step];
        NpcPortrait host = GetStepHost(step);
        UIArt.Set(npcPortraitImage, MajapahitArtDatabase.Npc(host));
        if (npcNameText != null) npcNameText.text = MajapahitArtDatabase.NpcName(host);
    }

    private void SetVisible(bool visible)
    {
        if (bannerRoot != null) bannerRoot.SetActive(visible);
        if (pointer != null) pointer.gameObject.SetActive(visible);
    }
}
