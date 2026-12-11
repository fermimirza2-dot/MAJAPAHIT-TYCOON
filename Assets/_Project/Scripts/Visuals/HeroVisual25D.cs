using UnityEngine;

/// <summary>
/// Cosmetic 2.5D patrol + attack loop for heroes in the currently viewed zone.
/// Visibility is event-driven (zone teleport / roster change), never polled per frame.
/// </summary>
[RequireComponent(typeof(HeroAgent))]
public class HeroVisual25D : MonoBehaviour
{
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    public Animator animator;
    public Transform visualBodyTransform;
    public GameObject healthBarCanvas;

    public float moveSpeed = 2.8f;
    public float patrolRadius = 6.0f;
    public float attackInterval = 1.6f;

    private HeroAgent heroAgent;
    private SpriteRenderer bodyRenderer;
    private HeroJob appliedJob = (HeroJob)(-1);
    private CutoutRig25D rig;
    private JobSkillController skillController;
    private Vector3 zoneCenterAnchor;
    private Vector3 currentTargetPos;
    private float stateTimer = 0f;
    private bool isEngagedInCombat = false;
    private bool isVisualActive = true;
    private bool subscribed = false;

    void Awake()
    {
        heroAgent = GetComponent<HeroAgent>();
        skillController = GetComponent<JobSkillController>();
    }

    void Start()
    {
        if (skillController != null) skillController.OnSkillTriggered += HandleSkillAnimation;
        heroAgent.OnPassiveTriggered += HandlePassiveTriggered;

        WorldMapManager world = WorldMapManager.Instance;
        if (world != null)
        {
            world.OnViewedZoneChanged += HandleViewedZoneChanged;
            world.OnZoneRosterChanged += HandleZoneRosterChanged;
            subscribed = true;
        }

        ApplyJobArt();
        SetVisualActive(false);
        RefreshVisibility(true);
    }

    /// <summary>
    /// Swaps the placeholder body for the job's art (cached; only re-applied if the job changes). Jobs with a cut-out
    /// rig get an animated rig under the body transform and the flat sprite is hidden; others keep the flat sprite.
    /// </summary>
    public void ApplyJobArt()
    {
        if (heroAgent == null || appliedJob == heroAgent.job) return;
        if (bodyRenderer == null && visualBodyTransform != null) bodyRenderer = visualBodyTransform.GetComponent<SpriteRenderer>();

        if (rig != null) { Destroy(rig.gameObject); rig = null; }
        GameObject rigPrefab = MajapahitArtDatabase.HeroRig(heroAgent.job);
        if (rigPrefab != null && visualBodyTransform != null)
        {
            GameObject instance = Instantiate(rigPrefab, visualBodyTransform, false);
            rig = instance.GetComponent<CutoutRig25D>();
        }

        if (bodyRenderer != null)
        {
            Sprite art = MajapahitArtDatabase.Hero(heroAgent.job);
            if (art != null) { bodyRenderer.sprite = art; bodyRenderer.color = Color.white; }
            bodyRenderer.enabled = rig == null;
        }
        appliedJob = heroAgent.job;
    }

    /// <summary>The animated rig for this hero's job, or null when the job uses the flat sprite.</summary>
    public CutoutRig25D Rig => rig;

    void OnDestroy()
    {
        if (skillController != null) skillController.OnSkillTriggered -= HandleSkillAnimation;
        if (heroAgent != null) heroAgent.OnPassiveTriggered -= HandlePassiveTriggered;
        if (subscribed && WorldMapManager.Instance != null)
        {
            WorldMapManager.Instance.OnViewedZoneChanged -= HandleViewedZoneChanged;
            WorldMapManager.Instance.OnZoneRosterChanged -= HandleZoneRosterChanged;
        }
    }

    void Update()
    {
        if (rig != null) rig.SetKnockedOut(heroAgent.IsKnockedOut);
        if (!isVisualActive || heroAgent.IsKnockedOut) return;
        HandleAutonomousMovementAndCombat();
    }

    private void HandleViewedZoneChanged(MapZoneData zone) => RefreshVisibility(true);
    private void HandleZoneRosterChanged(MapZoneData zone) => RefreshVisibility(false);

    private void RefreshVisibility(bool forceReposition)
    {
        WorldMapManager world = WorldMapManager.Instance;
        MapZoneData viewed = world != null ? world.currentViewedZone : null;
        bool shouldBeVisible = viewed != null && viewed.assignedHeroes.Contains(heroAgent);

        if (shouldBeVisible && (forceReposition || !isVisualActive) && viewed.cameraAnchorPoint != null)
        {
            Vector3 anchor = viewed.cameraAnchorPoint.position;
            zoneCenterAnchor = new Vector3(anchor.x, 0f, anchor.z);
            transform.position = zoneCenterAnchor + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            isEngagedInCombat = false;
            PickNewPatrolPoint();
        }

        if (shouldBeVisible != isVisualActive) SetVisualActive(shouldBeVisible);
    }

    private void SetVisualActive(bool active)
    {
        isVisualActive = active;
        if (visualBodyTransform != null) visualBodyTransform.gameObject.SetActive(active);
        if (healthBarCanvas != null) healthBarCanvas.SetActive(active);
    }

    private void HandleAutonomousMovementAndCombat()
    {
        stateTimer -= Time.deltaTime;

        if (!isEngagedInCombat)
        {
            Vector3 moveDir = currentTargetPos - transform.position;
            moveDir.y = 0f;

            if (moveDir.sqrMagnitude > 0.0625f)
            {
                transform.position += moveDir.normalized * moveSpeed * Time.deltaTime;
                FaceDirection(moveDir.x);
                if (animator != null) animator.SetBool(IsMovingHash, true);
                if (rig != null) rig.SetMoving(true);
            }
            else
            {
                isEngagedInCombat = true;
                stateTimer = attackInterval;
                if (animator != null) animator.SetBool(IsMovingHash, false);
                if (rig != null) rig.SetMoving(false);
                TriggerAttackAnimation();
            }
        }
        else if (stateTimer <= 0f)
        {
            TriggerAttackAnimation();
            stateTimer = attackInterval;
            if (Random.value < 0.45f)
            {
                isEngagedInCombat = false;
                PickNewPatrolPoint();
            }
        }
    }

    private void PickNewPatrolPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        currentTargetPos = zoneCenterAnchor + new Vector3(randomCircle.x, 0f, randomCircle.y);
    }

    private void FaceDirection(float dirX)
    {
        if (visualBodyTransform == null || Mathf.Abs(dirX) < 0.05f) return;
        Vector3 scale = visualBodyTransform.localScale;
        scale.x = dirX > 0 ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        visualBodyTransform.localScale = scale;
    }

    private void TriggerAttackAnimation()
    {
        if (animator != null) animator.SetTrigger(AttackHash);
        if (rig != null) rig.PlayAttack();

        FloatingTextManager ftm = FloatingTextManager.Instance;
        if (ftm == null) return;

        int dmgDisplay = Mathf.RoundToInt(heroAgent.CalculateCombatPower() * 0.25f);
        bool crit = Random.value <= 0.25f;
        SkillImpactVfxManager vfx = SkillImpactVfxManager.Instance;
        if (vfx != null) vfx.PlayHit(heroAgent.job, transform.position + ImpactOffset(), crit);
        ftm.SpawnText(transform.position, NumberFormatter.FormatCompact(crit ? dmgDisplay * 2 : dmgDisplay),
            crit ? FloatingTextType.CriticalDamage : FloatingTextType.NormalDamage);
    }

    private void HandleSkillAnimation(HeroAgent agent, string skillName, float value)
    {
        if (!isVisualActive) return;
        if (animator != null) animator.SetTrigger(AttackHash);
        if (rig != null) rig.PlayAttack();

        SkillImpactVfxManager vfx = SkillImpactVfxManager.Instance;
        if (vfx != null)
        {
            // Support skills land on the hero; offensive skills land in front of them.
            bool selfCentered = heroAgent.job == HeroJob.Tabib || heroAgent.job == HeroJob.Bhayangkara || heroAgent.job == HeroJob.EmpuKeris;
            vfx.PlaySkill(heroAgent.job, selfCentered ? transform.position : transform.position + ImpactOffset());
        }

        FloatingTextManager ftm = FloatingTextManager.Instance;
        if (ftm == null) return;

        bool isHealer = heroAgent.job == HeroJob.Tabib;
        ftm.SpawnText(transform.position,
            isHealer ? NumberFormatter.FormatCompact((long)value) : skillName,
            isHealer ? FloatingTextType.Heal : FloatingTextType.SkillName);
    }

    /// <summary>Point in front of the hero in the direction it faces (no allocation).</summary>
    private Vector3 ImpactOffset()
    {
        float facing = visualBodyTransform != null && visualBodyTransform.localScale.x < 0f ? -1f : 1f;
        return new Vector3(0.9f * facing, 0f, 0f);
    }

    private void HandlePassiveTriggered(HeroAgent agent, EquipmentPassive passive, float value)
    {
        if (!isVisualActive || passive == EquipmentPassive.None) return;
        FloatingTextManager ftm = FloatingTextManager.Instance;
        if (ftm == null) return;
        // Display names are cached constants in PassiveLibrary: no per-proc string building.
        ftm.SpawnText(transform.position, PassiveLibrary.GetDisplayName(passive), FloatingTextType.RareDrop);
    }
}
