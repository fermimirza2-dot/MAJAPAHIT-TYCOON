using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Pooled 2.5D sprite impacts (Kris Slash, Surya Nova, Tirta Amerta Heal...). Each effect is a billboard
/// SpriteRenderer that pops in, drifts up and fades out; finished effects return to the pool.
/// Only active effects are ticked, so the manager costs nothing while the battlefield is quiet.
/// </summary>
public class SkillImpactVfxManager : MonoBehaviour
{
    public static SkillImpactVfxManager Instance;

    [Tooltip("Pre-warmed effect objects. The pool grows on demand up to Max Active.")]
    public int initialPoolSize = 16;
    [Tooltip("Hard cap on simultaneous effects (oldest-first effects are never interrupted; new ones are skipped).")]
    public int maxActive = 24;
    [Tooltip("World-space size of an effect at scale 1 (the longest side of the sprite).")]
    public float baseWorldSize = 1.6f;
    public float lifetime = 0.55f;
    public float riseSpeed = 0.6f;
    [Tooltip("Matches the isometric billboard rotation used by heroes, monsters and buildings.")]
    public Vector3 billboardEuler = new Vector3(35f, 45f, 0f);
    public int sortingOrder = 60;
    public bool vfxEnabled = true;

    private class ActiveVfx
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public float age;
        public float lifetime;
        public float targetScale;
        public Vector3 velocity;
    }

    private readonly Stack<ActiveVfx> pool = new Stack<ActiveVfx>();
    private readonly List<ActiveVfx> active = new List<ActiveVfx>();
    private Quaternion billboardRotation;

    void Awake()
    {
        Instance = this;
        billboardRotation = Quaternion.Euler(billboardEuler);
        for (int i = 0; i < initialPoolSize; i++) pool.Push(CreateEffect());
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private ActiveVfx CreateEffect()
    {
        GameObject go = new GameObject("VFX");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        go.SetActive(false);
        return new ActiveVfx { transform = go.transform, renderer = sr };
    }

    /// <summary>Plays an effect at a world position. Returns false when the sprite is missing, VFX are off or the cap is reached.</summary>
    public bool Play(SkillVfx vfx, Vector3 worldPosition, float scale = 1f)
    {
        if (!vfxEnabled || active.Count >= maxActive) return false;
        Sprite sprite = MajapahitArtDatabase.Vfx(vfx);
        if (sprite == null) return false;

        ActiveVfx fx = pool.Count > 0 ? pool.Pop() : CreateEffect();
        fx.renderer.sprite = sprite;
        fx.renderer.color = Color.white;
        fx.renderer.flipX = Random.value < 0.5f && vfx != SkillVfx.CriticalFlash;   // the CRIT! lettering must stay readable

        Vector2 size = sprite.bounds.size;
        float longest = Mathf.Max(size.x, size.y);
        fx.targetScale = longest > 0.0001f ? baseWorldSize * scale / longest : scale;
        fx.age = 0f;
        fx.lifetime = vfx == SkillVfx.AscensionRadiance || vfx == SkillVfx.TirtaAmertaHeal ? lifetime * 1.6f : lifetime;
        fx.velocity = new Vector3(0f, IsGroundEffect(vfx) ? 0f : riseSpeed, 0f);

        fx.transform.position = worldPosition + new Vector3(0f, 0.9f, 0f);
        fx.transform.rotation = billboardRotation;
        fx.transform.localScale = Vector3.one * (fx.targetScale * 0.6f);
        fx.transform.gameObject.SetActive(true);
        active.Add(fx);
        return true;
    }

    /// <summary>A hero's signature skill impact.</summary>
    public bool PlaySkill(HeroJob job, Vector3 worldPosition) => Play(MajapahitArtDatabase.JobSkillVfx(job), worldPosition, 1.25f);

    /// <summary>A basic attack impact; crits use the Critical Flash.</summary>
    public bool PlayHit(HeroJob job, Vector3 worldPosition, bool crit) =>
        Play(crit ? SkillVfx.CriticalFlash : MajapahitArtDatabase.JobBasicHitVfx(job), worldPosition, crit ? 1.1f : 0.75f);

    public int ActiveCount => active.Count;

    private static bool IsGroundEffect(SkillVfx vfx) =>
        vfx == SkillVfx.HeavyImpact || vfx == SkillVfx.TirtaAmertaHeal || vfx == SkillVfx.BesalenForgeSparks;

    void Update()
    {
        int count = active.Count;
        if (count == 0) return;
        Tick(Time.deltaTime);
    }

    /// <summary>Advances every active effect (public for tests).</summary>
    public void Tick(float dt)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            ActiveVfx fx = active[i];
            fx.age += dt;
            float t = fx.age / fx.lifetime;
            if (t >= 1f)
            {
                fx.transform.gameObject.SetActive(false);
                active[i] = active[active.Count - 1];
                active.RemoveAt(active.Count - 1);
                pool.Push(fx);
                continue;
            }

            // Pop to full size in the first 20%, then hold; fade out over the last 45%.
            float grow = t < 0.2f ? Mathf.Lerp(0.6f, 1.05f, t / 0.2f) : 1.05f - 0.05f * ((t - 0.2f) / 0.8f);
            fx.transform.localScale = Vector3.one * (fx.targetScale * grow);
            fx.transform.position += fx.velocity * dt;

            Color c = fx.renderer.color;
            c.a = t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f;
            fx.renderer.color = c;
        }
    }
}
