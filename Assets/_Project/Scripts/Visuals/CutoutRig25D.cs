using UnityEngine;

/// <summary>
/// Procedural animator for cut-out character rigs (separate body-part sprites on a joint hierarchy, built by
/// "Majapahit Tycoon/6. Build Cut-out Rig Prefabs"). No AnimationClips: idle breathing, walk cycle, weapon swing,
/// hit recoil, knock-out and eye blinks are computed from a few sine curves, so one rig works for every character.
/// Humanoids drive limbs; worms (Marsh Leech) ripple a segment chain. Allocation-free per frame.
/// </summary>
public class CutoutRig25D : MonoBehaviour
{
    public enum RigKind { Humanoid, Worm }

    // Joint roles resolved by the builder (-1 = this rig has no such part).
    public const int HEAD = 0, TORSO = 1, UPPER_ARM_L = 2, LOWER_ARM_L = 3, UPPER_ARM_R = 4, LOWER_ARM_R = 5,
                     THIGH_L = 6, SHIN_L = 7, THIGH_R = 8, SHIN_R = 9, ROLE_COUNT = 10;

    [Header("Built by the rig builder")]
    public RigKind kind = RigKind.Humanoid;
    [Tooltip("Child transform that carries whole-body offsets (bob, recoil, knock-out tilt).")]
    public Transform poseRoot;
    public Transform[] joints = new Transform[0];
    public float[] restAngles = new float[0];
    [Tooltip("Index into Joints for each role (Head, Torso, arms, legs); -1 when missing.")]
    public int[] roleJoint = new int[ROLE_COUNT];
    public SpriteRenderer[] renderers = new SpriteRenderer[0];
    public SpriteRenderer headRenderer;
    public Sprite headSprite;
    public Sprite blinkSprite;
    [Tooltip("Worms: head sprite shown while biting.")]
    public Sprite attackSprite;
    [Tooltip("True when the weapon is held in the left (screen-left) hand.")]
    public bool weaponInLeftHand;

    [Header("Motion")]
    public float idleSpeed = 2.0f;
    public float walkSpeed = 9.0f;
    public float walkLegSwing = 24f;
    public float walkArmSwing = 20f;
    public float attackDuration = 0.45f;
    public float hitDuration = 0.22f;
    public float koDuration = 0.4f;
    public Color hitTint = new Color(1f, 0.45f, 0.4f);
    public Vector2 blinkInterval = new Vector2(2.5f, 5f);
    public float blinkDuration = 0.12f;

    private bool moving;
    private bool knockedOut;
    private float time;
    private float attackTimer = -1f;
    private float hitTimer = -1f;
    private float koBlend;
    private float nextBlink;
    private float blinkTimer = -1f;
    private bool tinted;

    public bool IsMoving => moving;
    public bool IsAttacking => attackTimer >= 0f;
    public bool IsKnockedOut => knockedOut;

    void Awake()
    {
        time = Random.Range(0f, 10f);   // desynchronise rigs that spawn together
        ScheduleBlink();
    }

    // ------------------------------------------------------------------ Public API

    public void SetMoving(bool value) => moving = value;

    public void PlayAttack()
    {
        if (knockedOut) return;
        attackTimer = 0f;
        if (kind == RigKind.Worm && attackSprite != null && headRenderer != null) headRenderer.sprite = attackSprite;
    }

    public void PlayHit()
    {
        if (knockedOut) return;
        hitTimer = 0f;
    }

    public void SetKnockedOut(bool value)
    {
        if (knockedOut == value) return;
        knockedOut = value;
        if (value) { attackTimer = -1f; moving = false; }
    }

    /// <summary>Snaps every joint back to its rest pose (used when a pooled rig is re-shown).</summary>
    public void ResetPose()
    {
        attackTimer = hitTimer = blinkTimer = -1f;
        knockedOut = false;
        koBlend = 0f;
        moving = false;
        for (int i = 0; i < joints.Length; i++)
            if (joints[i] != null) joints[i].localRotation = Quaternion.Euler(0f, 0f, restAngles[i]);
        if (poseRoot != null) { poseRoot.localPosition = Vector3.zero; poseRoot.localRotation = Quaternion.identity; }
        if (headRenderer != null && headSprite != null) headRenderer.sprite = headSprite;
        SetTint(false);
    }

    // ------------------------------------------------------------------ Animation

    void Update() => Tick(Time.deltaTime);

    /// <summary>Advances the animation by dt seconds (public for tests and editor previews).</summary>
    public void Tick(float dt)
    {
        time += dt;
        if (attackTimer >= 0f)
        {
            attackTimer += dt;
            if (attackTimer >= attackDuration)
            {
                attackTimer = -1f;
                if (kind == RigKind.Worm && headRenderer != null && headSprite != null) headRenderer.sprite = headSprite;
            }
        }
        if (hitTimer >= 0f)
        {
            hitTimer += dt;
            if (hitTimer >= hitDuration) hitTimer = -1f;
        }
        koBlend = Mathf.MoveTowards(koBlend, knockedOut ? 1f : 0f, koDuration > 0f ? dt / koDuration : 1f);
        TickBlink(dt);
        SetTint(hitTimer >= 0f);

        if (kind == RigKind.Worm) PoseWorm();
        else PoseHumanoid();
    }

    private void PoseHumanoid()
    {
        float idle = Mathf.Sin(time * idleSpeed);
        float bobY = 0.012f * idle;
        float torso = 0f, head = 1.5f * idle;
        float armL = 3f * idle, armR = -3f * idle, foreL = 0f, foreR = 0f;
        float thighL = 0f, thighR = 0f, shinL = 0f, shinR = 0f;

        if (moving)
        {
            float p = Mathf.Sin(time * walkSpeed);
            thighL = walkLegSwing * p; thighR = -walkLegSwing * p;
            shinL = -18f * Mathf.Max(0f, -p); shinR = -18f * Mathf.Max(0f, p);
            armL = -walkArmSwing * p; armR = walkArmSwing * p;
            foreL = foreR = 8f;
            bobY = 0.03f * Mathf.Abs(Mathf.Cos(time * walkSpeed));
        }

        if (attackTimer >= 0f)
        {
            float u = attackTimer / attackDuration;
            float swing = AttackSwing(u);
            if (weaponInLeftHand) armL = swing; else armR = swing;
            torso = 6f * Mathf.Sin(Mathf.Min(1f, u / 0.5f) * Mathf.PI);
        }

        float recoil = hitTimer >= 0f ? -0.08f * Mathf.Sin(hitTimer / hitDuration * Mathf.PI) : 0f;

        Apply(TORSO, torso); Apply(HEAD, head);
        Apply(UPPER_ARM_L, armL); Apply(UPPER_ARM_R, armR); Apply(LOWER_ARM_L, foreL); Apply(LOWER_ARM_R, foreR);
        Apply(THIGH_L, thighL); Apply(THIGH_R, thighR); Apply(SHIN_L, shinL); Apply(SHIN_R, shinR);

        if (poseRoot != null)
        {
            poseRoot.localPosition = new Vector3(recoil, bobY * (1f - koBlend), 0f);
            poseRoot.localRotation = Quaternion.Euler(0f, 0f, 82f * koBlend);   // falls backwards when knocked out
        }
    }

    private void PoseWorm()
    {
        float speed = moving ? 9f : 6f;
        float amp = moving ? 6f : 4f;
        float lunge = 0f;
        if (attackTimer >= 0f) lunge = -0.25f * Mathf.Sin(attackTimer / attackDuration * Mathf.PI);   // head faces -x
        for (int i = 1; i < joints.Length; i++)
            if (joints[i] != null) joints[i].localRotation = Quaternion.Euler(0f, 0f, restAngles[i] + amp * Mathf.Sin(time * speed - i * 0.9f));
        float recoil = hitTimer >= 0f ? 0.08f * Mathf.Sin(hitTimer / hitDuration * Mathf.PI) : 0f;
        if (poseRoot != null)
        {
            poseRoot.localPosition = new Vector3(lunge + recoil, 0f, 0f);
            poseRoot.localRotation = Quaternion.Euler(0f, 0f, 180f * koBlend);  // belly-up when knocked out
        }
    }

    /// <summary>Weapon-arm angle over one attack (u 0..1, facing +x): wind up backwards, strike forwards, recover.</summary>
    public static float AttackSwing(float u)
    {
        if (u < 0.3f) return -60f * (u / 0.3f);
        if (u < 0.5f) return -60f + 160f * ((u - 0.3f) / 0.2f);
        return 100f * (1f - (u - 0.5f) / 0.5f);
    }

    private void Apply(int role, float extraDegrees)
    {
        int j = roleJoint != null && role < roleJoint.Length ? roleJoint[role] : -1;
        if (j < 0 || j >= joints.Length || joints[j] == null) return;
        joints[j].localRotation = Quaternion.Euler(0f, 0f, restAngles[j] + extraDegrees);
    }

    /// <summary>Current extra rotation of a role relative to rest (tests / debugging).</summary>
    public float GetRoleAngle(int role)
    {
        int j = roleJoint != null && role < roleJoint.Length ? roleJoint[role] : -1;
        if (j < 0 || joints[j] == null) return 0f;
        return Mathf.DeltaAngle(restAngles[j], joints[j].localRotation.eulerAngles.z);
    }

    private void TickBlink(float dt)
    {
        if (headRenderer == null || blinkSprite == null || headSprite == null || knockedOut) return;
        if (kind == RigKind.Worm && attackTimer >= 0f) return;   // mouth-open sprite wins
        if (blinkTimer >= 0f)
        {
            blinkTimer += dt;
            if (blinkTimer >= blinkDuration) { blinkTimer = -1f; headRenderer.sprite = headSprite; ScheduleBlink(); }
            return;
        }
        nextBlink -= dt;
        if (nextBlink <= 0f) { blinkTimer = 0f; headRenderer.sprite = blinkSprite; }
    }

    private void ScheduleBlink() => nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);

    private void SetTint(bool on)
    {
        if (on == tinted) return;
        tinted = on;
        Color c = on ? hitTint : Color.white;
        for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].color = c;
    }
}
