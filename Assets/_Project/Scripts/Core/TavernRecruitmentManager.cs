using UnityEngine;
using System;
using System.Collections.Generic;

public enum HireResult { Success, CandidateNotFound, NotEnoughGobog, RosterFull, MissingHeroPrefab }

public class TavernRecruitmentManager : MonoBehaviour
{
    public static TavernRecruitmentManager Instance;

    public event Action<List<HeroCandidate>> OnCandidatesRefreshed;
    public event Action<HeroAgent> OnHeroHired;

    [Header("Tavern Settings")]
    [Tooltip("2.5D hero prefab with HeroAgent, JobSkillController and HeroVisual25D.")]
    public GameObject heroPrefab25D;
    [Tooltip("Where newly hired heroes appear in Trowulan.")]
    public Transform townSpawnPoint;
    public int maxCandidates = 4;
    [Tooltip("Seconds between free caravan refreshes.")]
    public float autoRefreshInterval = 300f;
    public int manualRefreshGoldCost = 150;

    [Header("Runtime Data")]
    public List<HeroCandidate> currentCandidates = new List<HeroCandidate>();
    public List<HeroAgent> hiredHeroes = new List<HeroAgent>();
    private float refreshTimer = 0f;

    private readonly string[] firstNames = { "Raden Wijaya", "Gajah", "Nambi", "Sora", "Ranggalawe", "Dyah Pitaloka", "Tribhuwana", "Kertarajasa", "Srikandi", "Larasati", "Damarsasih", "Anjasmara", "Ken", "Lembu" };
    private readonly string[] titles = { "the Tiger", "of the Sacred Pamor", "Hero of Nusantara", "Sun of Majapahit", "the Night Shadow", "the Jungle Conqueror", "the World-Wheel" };

    void Awake() => Instance = this;

    void Start() => GenerateNewCandidates(false);

    void Update()
    {
        refreshTimer += Time.deltaTime;
        if (refreshTimer >= autoRefreshInterval)
        {
            refreshTimer = 0f;
            GenerateNewCandidates(false);
        }
    }

    public float GetRemainingRefreshTime() => Mathf.Max(0f, autoRefreshInterval - refreshTimer);

    public int GetRosterCapacity() => TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetMaxHeroRosterCapacity() : 4;
    public bool IsRosterFull() => hiredHeroes.Count >= GetRosterCapacity();

    public bool TryManualRefresh(bool usePremiumScroll = false)
    {
        if (!usePremiumScroll)
        {
            GuildEconomyManager eco = GuildEconomyManager.Instance;
            if (eco == null || eco.guildTreasuryGold < manualRefreshGoldCost) return false;
            eco.guildTreasuryGold -= manualRefreshGoldCost;
        }

        refreshTimer = 0f;
        GenerateNewCandidates(usePremiumScroll);
        return true;
    }

    public static int GetJobUnlockPendopoLevel(HeroJob job)
    {
        switch (job)
        {
            case HeroJob.PendekarSilat: return 3;
            case HeroJob.TelikSandi: return 4;
            case HeroJob.EmpuKeris: return 5;
            case HeroJob.Pawang: return 7;
            case HeroJob.Resi: return 9;
            case HeroJob.Senopati: return 12;
            default: return 1;
        }
    }

    private List<HeroJob> GetUnlockedJobsByPendopoLevel()
    {
        int pendopoLevel = TownUpgradeManager.Instance != null ? TownUpgradeManager.Instance.GetBuildingLevel(TownBuildingType.Tavern) : 1;
        List<HeroJob> pool = new List<HeroJob>();
        foreach (HeroJob job in (HeroJob[])Enum.GetValues(typeof(HeroJob)))
        {
            if (pendopoLevel >= GetJobUnlockPendopoLevel(job)) pool.Add(job);
        }
        return pool;
    }

    public void GenerateNewCandidates(bool useSpecialScroll)
    {
        currentCandidates.Clear();
        List<HeroJob> unlockedJobs = GetUnlockedJobsByPendopoLevel();

        for (int i = 0; i < maxCandidates; i++)
        {
            HeroGrade rolledGrade = RollHeroGrade(useSpecialScroll);
            HeroJob rolledJob = unlockedJobs[UnityEngine.Random.Range(0, unlockedJobs.Count)];
            currentCandidates.Add(BuildCandidate(rolledJob, rolledGrade, true));
        }

        OnCandidatesRefreshed?.Invoke(currentCandidates);
    }

    private HeroCandidate BuildCandidate(HeroJob job, HeroGrade grade, bool rollTraits)
    {
        float gradeMult = 1f + ((int)grade * 0.35f);
        float jobHpMult, jobAtkMult;
        GetJobStatMultipliers(job, out jobHpMult, out jobAtkMult);

        HeroCandidate candidate = new HeroCandidate
        {
            candidateId = Guid.NewGuid().ToString(),
            heroName = GenerateRandomName(grade),
            job = job,
            grade = grade,
            baseHP = Mathf.Round(120f * gradeMult * jobHpMult),
            baseAttack = Mathf.Round(20f * gradeMult * jobAtkMult),
            hireCost = Mathf.RoundToInt(100 * Mathf.Pow(2.2f, (int)grade) * (job == HeroJob.Senopati ? 1.5f : 1.0f))
        };

        if (rollTraits)
        {
            AssignRandomTraits(candidate, grade >= HeroGrade.Heroic ? 2 : 1);
            if (candidate.traits.Exists(t => t.traitType == HeroTraitType.Greedy))
                candidate.hireCost = Mathf.RoundToInt(candidate.hireCost * 1.2f);
        }
        return candidate;
    }

    private static void GetJobStatMultipliers(HeroJob job, out float hpMult, out float atkMult)
    {
        switch (job)
        {
            case HeroJob.Bhayangkara: hpMult = 1.55f; atkMult = 0.85f; break;
            case HeroJob.PendekarSilat: hpMult = 1.25f; atkMult = 1.20f; break;
            case HeroJob.Pemanah:
            case HeroJob.TelikSandi: hpMult = 0.85f; atkMult = 1.40f; break;
            case HeroJob.Brahmana:
            case HeroJob.Resi: hpMult = 0.80f; atkMult = 1.45f; break;
            case HeroJob.Senopati: hpMult = 1.35f; atkMult = 1.35f; break;
            default: hpMult = 1.05f; atkMult = 1.05f; break;
        }
    }

    private HeroGrade RollHeroGrade(bool isPremiumScroll)
    {
        float roll = UnityEngine.Random.Range(0f, 100f);
        if (isPremiumScroll)
        {
            if (roll < 15f) return HeroGrade.Legendary;
            if (roll < 50f) return HeroGrade.Heroic;
            return HeroGrade.Rare;
        }

        if (roll < 1.5f) return HeroGrade.Legendary;
        if (roll < 10.0f) return HeroGrade.Heroic;
        if (roll < 35.0f) return HeroGrade.Rare;
        return HeroGrade.Normal;
    }

    private void AssignRandomTraits(HeroCandidate candidate, int count)
    {
        List<HeroTraitType> availableTypes = new List<HeroTraitType>((HeroTraitType[])Enum.GetValues(typeof(HeroTraitType)));
        for (int i = 0; i < count && availableTypes.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, availableTypes.Count);
            HeroTraitType chosen = availableTypes[idx];
            availableTypes.RemoveAt(idx);
            candidate.traits.Add(CreateTraitInfo(chosen));
        }
    }

    public static HeroTrait CreateTraitInfo(HeroTraitType type)
    {
        switch (type)
        {
            case HeroTraitType.Greedy: return new HeroTrait { traitType = type, traitName = "Greedy", description = "+25% Gobog from hunts, +20% hire cost." };
            case HeroTraitType.Lucky: return new HeroTrait { traitType = type, traitName = "Lucky", description = "+15% Rare/Epic/Legendary drop rate." };
            case HeroTraitType.Berserker: return new HeroTrait { traitType = type, traitName = "Berserker", description = "+20% Attack Power, -15% Max HP." };
            case HeroTraitType.Ironclad: return new HeroTrait { traitType = type, traitName = "Ironclad", description = "+25% Max HP." };
            case HeroTraitType.QuickLearner: return new HeroTrait { traitType = type, traitName = "Quick Learner", description = "+30% EXP gained from hunting." };
            case HeroTraitType.Frugal: return new HeroTrait { traitType = type, traitName = "Frugal", description = "-20% Jamu & healing cost in town." };
            default: return new HeroTrait { traitType = HeroTraitType.BossSlayer, traitName = "Boss Slayer", description = "+25% damage against Region Bosses." };
        }
    }

    private string GenerateRandomName(HeroGrade grade)
    {
        string baseName = firstNames[UnityEngine.Random.Range(0, firstNames.Length)];
        return grade >= HeroGrade.Heroic ? $"{baseName} {titles[UnityEngine.Random.Range(0, titles.Length)]}" : baseName;
    }

    // ------------------------------------------------------------------ Hiring

    public HeroAgent HireCandidate(string candidateId, string initialZoneId = "")
    {
        HireResult ignored;
        return HireCandidate(candidateId, initialZoneId, out ignored);
    }

    public HeroAgent HireCandidate(string candidateId, string initialZoneId, out HireResult result)
    {
        HeroCandidate candidate = currentCandidates.Find(c => c.candidateId == candidateId);
        GuildEconomyManager eco = GuildEconomyManager.Instance;

        if (candidate == null) { result = HireResult.CandidateNotFound; return null; }
        if (IsRosterFull()) { result = HireResult.RosterFull; return null; }
        if (eco == null || eco.guildTreasuryGold < candidate.hireCost) { result = HireResult.NotEnoughGobog; return null; }
        if (heroPrefab25D == null) { result = HireResult.MissingHeroPrefab; Debug.LogError("[Majapahit Tycoon] TavernRecruitmentManager.heroPrefab25D is not assigned."); return null; }

        eco.guildTreasuryGold -= candidate.hireCost;
        currentCandidates.Remove(candidate);

        HeroAgent agent = SpawnHero(candidate, initialZoneId, true);
        result = HireResult.Success;

        OnCandidatesRefreshed?.Invoke(currentCandidates);
        return agent;
    }

    /// <summary>Free starter recruit (first launch only). Bypasses cost but respects roster capacity.</summary>
    public HeroAgent HireStarterHero(HeroJob job, string zoneId)
    {
        if (heroPrefab25D == null || IsRosterFull()) return null;
        HeroCandidate starter = BuildCandidate(job, HeroGrade.Normal, false);
        return SpawnHero(starter, zoneId, false);
    }

    private HeroAgent SpawnHero(HeroCandidate candidate, string zoneId, bool isRecruit)
    {
        HeroAgent agent = InstantiateHeroObject(candidate.heroName, candidate.job);
        if (agent == null) return null;

        agent.heroName = candidate.heroName;
        agent.job = candidate.job;
        agent.grade = candidate.grade;
        agent.level = 1;
        agent.experience = 0;
        agent.baseAttack = candidate.baseAttack;
        agent.traits = new List<HeroTrait>(candidate.traits);

        float hpMult = agent.GetTraitMultiplier(HeroTraitType.Ironclad, 0.25f) * (agent.HasTrait(HeroTraitType.Berserker) ? 0.85f : 1f);
        agent.maxHP = Mathf.Round(candidate.baseHP * hpMult);
        agent.currentHP = agent.maxHP;

        RegisterHero(agent, zoneId, isRecruit);
        return agent;
    }

    /// <summary>Rebuilds a hero from save data (called by SaveAndOfflineManager).</summary>
    public HeroAgent RespawnHeroFromSave(HeroSaveData data)
    {
        if (data == null || heroPrefab25D == null) return null;

        HeroAgent agent = InstantiateHeroObject(data.heroName, data.job);
        if (agent == null) return null;

        agent.heroName = data.heroName;
        agent.job = data.job;
        agent.grade = data.grade;
        agent.level = Mathf.Max(1, data.level);
        agent.experience = data.experience;
        agent.personalGold = data.personalGold;
        agent.baseAttack = data.baseAttack > 0f ? data.baseAttack : 20f;
        agent.maxHP = Mathf.Max(1f, data.maxHP);
        agent.traits = data.traits ?? new List<HeroTrait>();

        agent.equippedItems.Clear();
        if (data.equippedItemsList != null)
        {
            foreach (var eq in data.equippedItemsList)
            {
                if (eq == null) continue;
                PassiveLibrary.MigrateItem(eq); // one-time text → enum upgrade for older saves
                agent.equippedItems[eq.slot] = eq;
            }
        }
        agent.InvalidatePassiveCache();
        agent.currentHP = Mathf.Clamp(data.currentHP, 0f, agent.EffectiveMaxHP);

        RegisterHero(agent, data.assignedZoneId, false);
        if (agent.IsKnockedOut) agent.RecoverInTown();
        return agent;
    }

    private HeroAgent InstantiateHeroObject(string heroName, HeroJob job)
    {
        Vector3 spawnPos = townSpawnPoint != null ? townSpawnPoint.position : Vector3.zero;
        GameObject heroObj = Instantiate(heroPrefab25D, spawnPos, Quaternion.identity);
        heroObj.name = $"Hero_{heroName}_{job}";

        HeroAgent agent = heroObj.GetComponent<HeroAgent>();
        if (agent == null)
        {
            Debug.LogError("[Majapahit Tycoon] Hero prefab is missing a HeroAgent component.");
            Destroy(heroObj);
        }
        else
        {
            // Job must be known before JobSkillController.Start picks the skill.
            agent.job = job;
        }
        return agent;
    }

    /// <param name="isRecruit">True only for paid Pendopo hires: OnHeroHired then fires (Royal Decrees, FTUE).
    /// Starter heroes and heroes restored from a save are registered silently.</param>
    private void RegisterHero(HeroAgent agent, string zoneId, bool isRecruit)
    {
        hiredHeroes.Add(agent);

        WorldMapManager world = WorldMapManager.Instance;
        if (world != null && !string.IsNullOrEmpty(zoneId) && !world.TryAssignHeroToZone(agent, zoneId))
        {
            // Requested zone is full: deploy to the first zone with room, otherwise stay idle in Trowulan.
            string fallback = world.FindFirstZoneWithFreeSlot();
            if (!string.IsNullOrEmpty(fallback)) world.TryAssignHeroToZone(agent, fallback);
        }

        if (isRecruit) OnHeroHired?.Invoke(agent);
    }
}
