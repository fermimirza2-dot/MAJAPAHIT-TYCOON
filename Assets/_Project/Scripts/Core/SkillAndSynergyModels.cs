using System;

[Serializable]
public class SquadSynergyBonus
{
    public string synergyName;
    public string description;
    public float cpMultiplier = 1.0f;
    public float damageReduction = 0f;
    public float bonusDropRate = 0f;
    public MapHazard counteredHazard = MapHazard.None;
    public MapHazard secondaryCounteredHazard = MapHazard.None;

    public bool Counters(MapHazard hazard)
    {
        return hazard != MapHazard.None && (counteredHazard == hazard || secondaryCounteredHazard == hazard);
    }
}

[Serializable]
public class JobSkillData
{
    public string skillName;
    public HeroJob ownerJob;
    public float cooldownSeconds;
    public float powerScaling;
    public string tacticalEffect;
}
