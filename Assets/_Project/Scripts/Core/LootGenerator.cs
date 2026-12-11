using UnityEngine;

public class LootGenerator : MonoBehaviour
{
    public static LootGenerator Instance;

    private const int PITY_THRESHOLD = 100;
    private int pityCounter = 0;

    void Awake() => Instance = this;

    public EquipmentItem TryGenerateDrop(int mapTier, int recommendedCP, int squadCP, bool isBoss, HeroAgent hunter = null, float extraDropBonus = 0f)
    {
        float dropMult = 1f + extraDropBonus;
        if (recommendedCP > 0 && squadCP < recommendedCP)
        {
            float diffRatio = (float)(recommendedCP - squadCP) / recommendedCP;
            dropMult += Mathf.Clamp(diffRatio * 0.5f, 0f, 0.5f);
        }

        if (hunter != null)
        {
            dropMult *= hunter.GetTraitMultiplier(HeroTraitType.Lucky, 0.15f);
        }

        float baseDropChance = isBoss ? 0.65f : 0.12f;
        if (Random.value > baseDropChance * dropMult) return null;

        ItemRarity rolledRarity = RollRarity(isBoss);
        if (rolledRarity >= ItemRarity.Epic) pityCounter = 0;
        else pityCounter++;

        EquipmentItem item = new EquipmentItem
        {
            itemId = System.Guid.NewGuid().ToString(),
            tier = mapTier,
            rarity = rolledRarity,
            slot = (EquipSlot)Random.Range(0, 3),
            upgradeLevel = 0,
            baseMainStat = 25f * Mathf.Pow(1.55f, mapTier - 1)
        };

        item.itemName = $"{rolledRarity} T{mapTier} {item.slot}";

        int subStatCount = (int)rolledRarity;
        for (int i = 0; i < subStatCount; i++)
        {
            string chosenStat = SubStatNames.Pool[Random.Range(0, SubStatNames.Pool.Length)];
            float val = Random.Range(5f, 15f) * (1f + (int)rolledRarity * 0.2f);
            item.subStats.Add(new SubStat { statName = chosenStat, value = Mathf.Round(val * 10f) / 10f });
        }

        if (rolledRarity == ItemRarity.Legendary)
        {
            item.passive = EquipmentPassive.PamorRadiance;
            item.uniquePassive = PassiveLibrary.GetDisplayText(item.passive);
        }

        return item;
    }

    private ItemRarity RollRarity(bool isBoss)
    {
        if (pityCounter >= PITY_THRESHOLD) return ItemRarity.Epic;

        float roll = Random.Range(0f, 100f);
        if (isBoss)
        {
            if (roll < 10f) return ItemRarity.Legendary;
            if (roll < 35f) return ItemRarity.Epic;
            if (roll < 80f) return ItemRarity.Rare;
            return ItemRarity.Uncommon;
        }

        if (roll < 0.2f) return ItemRarity.Legendary;
        if (roll < 2.0f) return ItemRarity.Epic;
        if (roll < 10.0f) return ItemRarity.Rare;
        if (roll < 35.0f) return ItemRarity.Uncommon;
        return ItemRarity.Common;
    }
}
