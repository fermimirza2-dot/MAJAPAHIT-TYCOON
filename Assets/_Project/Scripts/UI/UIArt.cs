using UnityEngine;
using UnityEngine.UI;

/// <summary>Null-safe sprite assignment for UI Images: hides the Image when no art is available (no white squares).</summary>
public static class UIArt
{
    public static void Set(Image image, Sprite sprite, bool preserveAspect = true)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.preserveAspect = preserveAspect;
        image.enabled = sprite != null;
    }

    public static void Set(Image image, Sprite sprite, Color tint)
    {
        Set(image, sprite);
        if (image != null) image.color = tint;
    }

    public static Color RarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Legendary: return new Color(1f, 0.8f, 0.15f);
            case ItemRarity.Epic: return new Color(0.75f, 0.3f, 0.95f);
            case ItemRarity.Rare: return new Color(0.25f, 0.65f, 1f);
            case ItemRarity.Uncommon: return new Color(0.35f, 0.85f, 0.4f);
            default: return new Color(0.75f, 0.75f, 0.75f);
        }
    }
}
