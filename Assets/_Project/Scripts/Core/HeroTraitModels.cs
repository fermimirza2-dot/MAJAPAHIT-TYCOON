using System;
using System.Collections.Generic;

public enum HeroGrade { Normal, Rare, Heroic, Legendary }

public enum HeroTraitType
{
    Greedy,         // +25% Gobog from monsters, +20% hire cost
    Lucky,          // +15% chance for Rare/Epic/Legendary drops
    Berserker,      // +20% Attack Power, -15% Max HP
    Ironclad,       // +25% Max HP
    QuickLearner,   // +30% EXP gained
    Frugal,         // -20% healing elixir cost in town
    BossSlayer      // +25% damage against Region Bosses
}

[Serializable]
public class HeroTrait
{
    public HeroTraitType traitType;
    public string traitName;
    public string description;
}

[Serializable]
public class HeroCandidate
{
    public string candidateId;
    public string heroName;
    public HeroJob job;
    public HeroGrade grade;
    public int hireCost;
    public float baseHP;
    public float baseAttack;
    public List<HeroTrait> traits = new List<HeroTrait>();
}
