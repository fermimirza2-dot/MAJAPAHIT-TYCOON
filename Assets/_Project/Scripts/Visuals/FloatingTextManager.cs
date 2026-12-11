using UnityEngine;
using System.Collections.Generic;

public enum FloatingTextType { NormalDamage, CriticalDamage, Heal, GoldGain, SkillName, RareDrop }

public class FloatingTextManager : MonoBehaviour
{
    public static FloatingTextManager Instance;

    public FloatingTextItem floatingTextPrefab;
    public int initialPoolSize = 35;

    public Color normalDamageColor = Color.white;
    public Color criticalDamageColor = new Color(1f, 0.25f, 0.15f);
    public Color healColor = new Color(0.25f, 0.95f, 0.4f);
    public Color goldColor = new Color(1f, 0.85f, 0.15f);
    public Color skillColor = new Color(0.35f, 0.8f, 1f);
    public Color rareDropColor = new Color(0.85f, 0.35f, 1f);

    private readonly Queue<FloatingTextItem> pool = new Queue<FloatingTextItem>();

    void Awake()
    {
        Instance = this;
        if (floatingTextPrefab == null) return;
        for (int i = 0; i < initialPoolSize; i++)
        {
            FloatingTextItem item = Instantiate(floatingTextPrefab, transform);
            item.gameObject.SetActive(false);
            pool.Enqueue(item);
        }
    }

    private FloatingTextItem GetFromPool() => pool.Count > 0 ? pool.Dequeue() : Instantiate(floatingTextPrefab, transform);
    private void ReturnToPool(FloatingTextItem item) => pool.Enqueue(item);

    public void SpawnText(Vector3 worldPosition, string content, FloatingTextType type)
    {
        if (floatingTextPrefab == null) return;

        Color chosenColor = normalDamageColor;
        float scale = 1.0f;
        bool isCrit = false;

        switch (type)
        {
            case FloatingTextType.NormalDamage: chosenColor = normalDamageColor; scale = 0.95f; break;
            case FloatingTextType.CriticalDamage: chosenColor = criticalDamageColor; scale = 1.35f; isCrit = true; content = $"CRIT! {content}"; break;
            case FloatingTextType.Heal: chosenColor = healColor; scale = 1.05f; content = $"+{content}"; break;
            case FloatingTextType.GoldGain: chosenColor = goldColor; scale = 1.0f; content = $"+{content}G"; break;
            case FloatingTextType.SkillName: chosenColor = skillColor; scale = 1.15f; isCrit = true; break;
            case FloatingTextType.RareDrop: chosenColor = rareDropColor; scale = 1.3f; isCrit = true; break;
        }

        GetFromPool().Initialize(content, chosenColor, worldPosition, scale, isCrit, ReturnToPool);
    }
}
