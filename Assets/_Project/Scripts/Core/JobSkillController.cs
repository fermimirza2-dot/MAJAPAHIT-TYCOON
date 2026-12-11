using UnityEngine;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(HeroAgent))]
public class JobSkillController : MonoBehaviour
{
    private HeroAgent hero;
    public JobSkillData activeSkill;
    private float currentCooldown = 0f;

    public event Action<HeroAgent, string, float> OnSkillTriggered;

    void Awake() => hero = GetComponent<HeroAgent>();
    void Start() => InitializeJobSkill();

    public void InitializeJobSkill()
    {
        if (hero == null) hero = GetComponent<HeroAgent>();
        activeSkill = CreateSkillForJob(hero.job);
        currentCooldown = 0f;
    }

    public static JobSkillData CreateSkillForJob(HeroJob job)
    {
        switch (job)
        {
            case HeroJob.Bhayangkara:
                return new JobSkillData { skillName = "Aegis of Gajah Mada", ownerJob = job, cooldownSeconds = 6.0f, powerScaling = 1.4f, tacticalEffect = "Taunts enemies and shields the most wounded ally." };
            case HeroJob.Pemanah:
                return new JobSkillData { skillName = "Pasopati Arrow Rain", ownerJob = job, cooldownSeconds = 5.0f, powerScaling = 2.3f, tacticalEffect = "High-crit volley that pierces 40% of enemy armor." };
            case HeroJob.Brahmana:
                return new JobSkillData { skillName = "Surya Chakra Nova", ownerJob = job, cooldownSeconds = 7.0f, powerScaling = 2.8f, tacticalEffect = "Solar AoE burst that shatters monster hordes." };
            case HeroJob.Tabib:
                return new JobSkillData { skillName = "Tirta Amerta Blessing", ownerJob = job, cooldownSeconds = 6.5f, powerScaling = 1.8f, tacticalEffect = "Heals the whole squad and cleanses toxins." };
            case HeroJob.PendekarSilat:
                return new JobSkillData { skillName = "White Tiger Flurry", ownerJob = job, cooldownSeconds = 4.5f, powerScaling = 2.1f, tacticalEffect = "Five rapid strikes that restore the warrior's own HP." };
            case HeroJob.TelikSandi:
                return new JobSkillData { skillName = "Shadow Kris Ambush", ownerJob = job, cooldownSeconds = 5.5f, powerScaling = 2.6f, tacticalEffect = "2.5x critical backstab that steals bonus Gobog." };
            case HeroJob.EmpuKeris:
                return new JobSkillData { skillName = "Pamor Tempering", ownerJob = job, cooldownSeconds = 7.5f, powerScaling = 1.6f, tacticalEffect = "Empowers every ally weapon for +30% burst damage." };
            case HeroJob.Pawang:
                return new JobSkillData { skillName = "Spirit Panther Call", ownerJob = job, cooldownSeconds = 6.0f, powerScaling = 2.4f, tacticalEffect = "A spectral black panther pounces and shields the squad." };
            case HeroJob.Resi:
                return new JobSkillData { skillName = "Black Mist Hex", ownerJob = job, cooldownSeconds = 6.5f, powerScaling = 2.5f, tacticalEffect = "Defense-piercing curse that drains life." };
            case HeroJob.Senopati:
                return new JobSkillData { skillName = "Nusantara Command", ownerJob = job, cooldownSeconds = 8.0f, powerScaling = 3.2f, tacticalEffect = "All-out squad strike with a simultaneous team heal." };
            default:
                return null;
        }
    }

    public const float PEMANAH_BASE_CRIT_CHANCE = 0.35f;
    public const float PEMANAH_CRIT_MULTIPLIER = 2.0f;
    public const float BASE_CRIT_MULTIPLIER = 1.5f;

    /// <returns>Damage dealt by the skill this tick (0 if on cooldown, knocked out or support-only).</returns>
    public float TickSkillCombat(float deltaTime, List<HeroAgent> alliedSquad)
    {
        if (activeSkill == null || hero == null || hero.IsKnockedOut) return 0f;

        HeroPassiveModifiers passives = hero.Passives;
        // Ocean Gale / Grand Pamor: attack speed shortens the cooldown.
        currentCooldown -= deltaTime * passives.attackSpeedMultiplier;
        if (currentCooldown > 0f) return 0f;

        currentCooldown = activeSkill.cooldownSeconds;
        float skillValue = hero.CalculateCombatPower() * 0.25f * activeSkill.powerScaling;
        float healValue = skillValue * passives.healingMultiplier; // Sacred Ward
        float damage;

        switch (hero.job)
        {
            case HeroJob.Bhayangkara:
                HealLowestAlly(alliedSquad, healValue * 0.55f);
                damage = skillValue * 0.8f;
                break;
            case HeroJob.Pemanah:
                damage = skillValue;
                break;
            case HeroJob.Brahmana:
                damage = skillValue * 1.35f;
                break;
            case HeroJob.Tabib:
                for (int i = 0; i < alliedSquad.Count; i++) alliedSquad[i].Heal(healValue);
                OnSkillTriggered?.Invoke(hero, activeSkill.skillName, healValue);
                return 0f;
            case HeroJob.PendekarSilat:
                hero.Heal(healValue * 0.35f);
                damage = skillValue * 1.15f;
                break;
            case HeroJob.TelikSandi:
                damage = skillValue * 1.5f;
                if (GuildEconomyManager.Instance != null) GuildEconomyManager.Instance.AddHeroGoldAndTax(hero, 10);
                break;
            case HeroJob.EmpuKeris:
                damage = skillValue * (1f + alliedSquad.Count * 0.15f);
                break;
            case HeroJob.Pawang:
                HealLowestAlly(alliedSquad, healValue * 0.3f);
                damage = skillValue * 1.2f;
                break;
            case HeroJob.Resi:
                hero.Heal(healValue * 0.4f);
                damage = skillValue * 1.25f;
                break;
            case HeroJob.Senopati:
                for (int i = 0; i < alliedSquad.Count; i++) alliedSquad[i].Heal(healValue * 0.4f);
                damage = skillValue * 1.4f;
                break;
            default:
                return 0f;
        }

        damage = ApplyCritAndTwinStrike(damage, passives);
        OnSkillTriggered?.Invoke(hero, activeSkill.skillName, damage);
        return damage;
    }

    /// <summary>Crit (Pemanah base 35% + CritRate gear; Tidal Blessing / CritDamage raise the multiplier) and Ocean Gale twin strike.</summary>
    private float ApplyCritAndTwinStrike(float damage, HeroPassiveModifiers passives)
    {
        bool isRanger = hero.job == HeroJob.Pemanah;
        float critChance = (isRanger ? PEMANAH_BASE_CRIT_CHANCE : 0f) + passives.critChance;
        if (critChance > 0f && UnityEngine.Random.value <= critChance)
        {
            damage *= (isRanger ? PEMANAH_CRIT_MULTIPLIER : BASE_CRIT_MULTIPLIER) + passives.critDamageBonus;
        }

        if (passives.twinStrikeChance > 0f && UnityEngine.Random.value < passives.twinStrikeChance)
        {
            damage *= 2f;
            hero.NotifyPassiveTriggered(EquipmentPassive.OceanGale, damage);
        }
        return damage;
    }

    private static void HealLowestAlly(List<HeroAgent> squad, float amount)
    {
        HeroAgent target = null;
        float lowestRatio = 1.1f;
        for (int i = 0; i < squad.Count; i++)
        {
            HeroAgent member = squad[i];
            if (member == null || member.IsKnockedOut) continue;
            float ratio = member.HealthRatio;
            if (ratio < lowestRatio)
            {
                lowestRatio = ratio;
                target = member;
            }
        }
        if (target != null) target.Heal(amount);
    }
}
