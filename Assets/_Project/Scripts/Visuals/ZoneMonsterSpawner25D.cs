using UnityEngine;

/// <summary>
/// Puts the region's monsters (and its Region Boss during a raid) on screen around the currently viewed zone.
/// A fixed pool of SpriteRenderers is created once; zone changes, kills and boss events only re-use them.
/// Tiers with a cut-out rig get one animated rig per pooled slot (rebuilt only when the viewed tier changes).
/// Purely cosmetic: the simulation lives in WorldMapManager / RegionBossManager.
/// </summary>
public class ZoneMonsterSpawner25D : MonoBehaviour
{
    public const int MONSTER_POOL_SIZE = 4;

    [Header("Layout")]
    public float spawnRadius = 6.5f;
    public float minDistanceFromCenter = 2.5f;
    public Vector3 bossOffset = new Vector3(3.5f, 0f, 3.5f);
    public Vector3 billboardEuler = new Vector3(35f, 45f, 0f);

    [Header("Animation")]
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 2.4f;
    public float defeatDuration = 0.35f;
    public float respawnDelay = 0.9f;
    public float bossScale = 1.35f;
    public Color enragedTint = new Color(1f, 0.55f, 0.5f);

    private Transform[] monsters;
    private SpriteRenderer[] monsterRenderers;
    private Vector3[] homePositions;
    private float[] stateTimers;     // >0 while dying/respawning
    private bool[] isDying;
    private float[] phase;
    private CutoutRig25D[] rigs;
    private float[] attackClock;
    private int rigTier = -1;
    public float monsterAttackInterval = 2.4f;

    private Transform boss;
    private SpriteRenderer bossRenderer;
    private Vector3 bossHome;

    private MapZoneData viewedZone;
    private WorldMapManager world;
    private RegionBossManager bosses;
    private int nextVictim;

    void Awake()
    {
        Quaternion rot = Quaternion.Euler(billboardEuler);
        monsters = new Transform[MONSTER_POOL_SIZE];
        monsterRenderers = new SpriteRenderer[MONSTER_POOL_SIZE];
        homePositions = new Vector3[MONSTER_POOL_SIZE];
        stateTimers = new float[MONSTER_POOL_SIZE];
        isDying = new bool[MONSTER_POOL_SIZE];
        phase = new float[MONSTER_POOL_SIZE];
        rigs = new CutoutRig25D[MONSTER_POOL_SIZE];
        attackClock = new float[MONSTER_POOL_SIZE];

        for (int i = 0; i < MONSTER_POOL_SIZE; i++)
        {
            GameObject go = new GameObject("ZoneMonster_" + i);
            go.transform.SetParent(transform, false);
            go.transform.rotation = rot;
            monsters[i] = go.transform;
            monsterRenderers[i] = go.AddComponent<SpriteRenderer>();
            phase[i] = i * 1.7f;
            go.SetActive(false);
        }

        GameObject bossObj = new GameObject("ZoneBoss");
        bossObj.transform.SetParent(transform, false);
        bossObj.transform.rotation = rot;
        bossObj.transform.localScale = Vector3.one * bossScale;
        boss = bossObj.transform;
        bossRenderer = bossObj.AddComponent<SpriteRenderer>();
        bossObj.SetActive(false);
    }

    void Start()
    {
        world = WorldMapManager.Instance;
        if (world != null)
        {
            world.OnViewedZoneChanged += HandleViewedZoneChanged;
            world.OnMonstersSlain += HandleMonstersSlain;
        }
        bosses = RegionBossManager.Instance;
        if (bosses != null)
        {
            bosses.OnBossSpawned += HandleBossSpawned;
            bosses.OnBossDefeated += HandleBossDefeated;
            bosses.OnBossRaidFailed += HandleBossGone;
            bosses.OnBossDamaged += HandleBossDamaged;
        }
        if (world != null && world.currentViewedZone != null) HandleViewedZoneChanged(world.currentViewedZone);
    }

    void OnDestroy()
    {
        if (world != null)
        {
            world.OnViewedZoneChanged -= HandleViewedZoneChanged;
            world.OnMonstersSlain -= HandleMonstersSlain;
        }
        if (bosses != null)
        {
            bosses.OnBossSpawned -= HandleBossSpawned;
            bosses.OnBossDefeated -= HandleBossDefeated;
            bosses.OnBossRaidFailed -= HandleBossGone;
            bosses.OnBossDamaged -= HandleBossDamaged;
        }
    }

    void Update()
    {
        if (viewedZone == null) return;
        float t = Time.time;
        float dt = Time.deltaTime;

        for (int i = 0; i < MONSTER_POOL_SIZE; i++)
        {
            if (!monsters[i].gameObject.activeSelf) continue;

            if (stateTimers[i] > 0f)
            {
                stateTimers[i] -= dt;
                if (isDying[i])
                {
                    float k = Mathf.Clamp01(stateTimers[i] / defeatDuration);
                    monsters[i].localScale = Vector3.one * k;
                    if (stateTimers[i] <= 0f)
                    {
                        isDying[i] = false;
                        stateTimers[i] = respawnDelay;
                        monsters[i].localScale = Vector3.zero;
                        homePositions[i] = RandomSpot();
                    }
                    continue;
                }
                if (stateTimers[i] > 0f) continue;            // waiting to respawn
                monsters[i].localScale = Vector3.one;         // pop back in
                if (rigs[i] != null) rigs[i].ResetPose();
            }

            Vector3 p = homePositions[i];
            if (rigs[i] != null)
            {
                // The rig animates itself; it only needs a periodic swing at the heroes.
                attackClock[i] -= dt;
                if (attackClock[i] <= 0f) { rigs[i].PlayAttack(); attackClock[i] = monsterAttackInterval + phase[i] * 0.3f; }
            }
            else
            {
                p.y += Mathf.Abs(Mathf.Sin(t * bobSpeed + phase[i])) * bobAmplitude;
            }
            monsters[i].position = p;
        }

        if (boss.gameObject.activeSelf)
        {
            Vector3 bp = bossHome;
            bp.y += Mathf.Sin(t * 1.3f) * bobAmplitude * 1.5f;
            boss.position = bp;
        }
    }

    // ------------------------------------------------------------------ Events

    private void HandleViewedZoneChanged(MapZoneData zone)
    {
        viewedZone = zone;
        if (zone == null || zone.cameraAnchorPoint == null) { HideAll(); return; }

        Sprite monster = MajapahitArtDatabase.Monster(zone.mapTier);
        if (zone.mapTier != rigTier) RebuildRigs(zone.mapTier);
        for (int i = 0; i < MONSTER_POOL_SIZE; i++)
        {
            if (rigs[i] != null) rigs[i].ResetPose();
            monsterRenderers[i].enabled = rigs[i] == null;
            monsterRenderers[i].sprite = monster;
            monsterRenderers[i].flipX = (i % 2) == 1;
            monsters[i].localScale = Vector3.one;
            stateTimers[i] = 0f;
            isDying[i] = false;
            homePositions[i] = RandomSpot();
            monsters[i].position = homePositions[i];
            monsters[i].gameObject.SetActive(monster != null);
        }

        Vector3 c = zone.cameraAnchorPoint.position;
        bossHome = new Vector3(c.x, 0f, c.z) + bossOffset;
        bossRenderer.sprite = MajapahitArtDatabase.Boss(zone.mapTier);
        bossRenderer.color = Color.white;
        bool raidActive = bosses != null && bosses.IsBossActive(zone.zoneId);
        SetBossVisible(raidActive);
    }

    private void HandleMonstersSlain(MapZoneData zone, int kills)
    {
        if (zone != viewedZone || viewedZone == null) return;
        for (int k = 0; k < kills && k < MONSTER_POOL_SIZE; k++)
        {
            int i = nextVictim;
            nextVictim = (nextVictim + 1) % MONSTER_POOL_SIZE;
            if (!monsters[i].gameObject.activeSelf || stateTimers[i] > 0f) continue;
            isDying[i] = true;
            stateTimers[i] = defeatDuration;
            if (rigs[i] != null) rigs[i].PlayHit();
        }
    }

    private void HandleBossSpawned(RegionBossData data)
    {
        if (viewedZone != null && data.targetZoneId == viewedZone.zoneId) SetBossVisible(true);
    }

    private void HandleBossDefeated(RegionBossData data, EquipmentBlueprint bp)
    {
        // Victory radiance where the boss stood (only in the zone the player is watching).
        if (viewedZone != null && data.targetZoneId == viewedZone.zoneId && bossRenderer != null && bossRenderer.gameObject.activeSelf)
        {
            SkillImpactVfxManager vfx = SkillImpactVfxManager.Instance;
            if (vfx != null) vfx.Play(SkillVfx.AscensionRadiance, bossRenderer.transform.position, 2.2f);
        }
        HandleBossGone(data);
    }

    private void HandleBossGone(RegionBossData data)
    {
        if (viewedZone != null && data.targetZoneId == viewedZone.zoneId) SetBossVisible(false);
    }

    private void HandleBossDamaged(RegionBossData data, float damage, bool enraged)
    {
        if (viewedZone == null || data.targetZoneId != viewedZone.zoneId) return;
        bossRenderer.color = enraged ? enragedTint : Color.white;
    }

    // ------------------------------------------------------------------ Helpers

    private void SetBossVisible(bool visible)
    {
        bool show = visible && bossRenderer.sprite != null;
        boss.gameObject.SetActive(show);
        if (show)
        {
            boss.position = bossHome;
            bossRenderer.color = Color.white;
        }
    }

    /// <summary>Swaps the pooled monsters' rigs for the new tier (zone changes only, never per frame).</summary>
    private void RebuildRigs(int tier)
    {
        rigTier = tier;
        GameObject prefab = MajapahitArtDatabase.MonsterRig(tier);
        for (int i = 0; i < MONSTER_POOL_SIZE; i++)
        {
            if (rigs[i] != null) { Destroy(rigs[i].gameObject); rigs[i] = null; }
            if (prefab == null) continue;
            GameObject go = Instantiate(prefab, monsters[i], false);
            Vector3 sc = go.transform.localScale;
            if (i % 2 == 1) { sc.x = -sc.x; go.transform.localScale = sc; }   // alternate facing, like flipX on sprites
            rigs[i] = go.GetComponent<CutoutRig25D>();
            attackClock[i] = phase[i];
        }
    }

    private void HideAll()
    {
        for (int i = 0; i < MONSTER_POOL_SIZE; i++) monsters[i].gameObject.SetActive(false);
        boss.gameObject.SetActive(false);
    }

    private Vector3 RandomSpot()
    {
        if (viewedZone == null || viewedZone.cameraAnchorPoint == null) return Vector3.zero;
        Vector3 c = viewedZone.cameraAnchorPoint.position;
        Vector2 dir = Random.insideUnitCircle;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir.Normalize();
        float dist = Random.Range(minDistanceFromCenter, spawnRadius);
        return new Vector3(c.x + dir.x * dist, 0f, c.z + dir.y * dist);
    }
}
