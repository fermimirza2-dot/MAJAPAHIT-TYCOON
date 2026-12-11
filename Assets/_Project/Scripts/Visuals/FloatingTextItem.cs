using UnityEngine;
using TMPro;
using System;

[RequireComponent(typeof(TMP_Text))]
public class FloatingTextItem : MonoBehaviour
{
    private TMP_Text textMesh;
    private Transform mainCamTransform;
    private Action<FloatingTextItem> onReturnToPool;

    private float duration;
    private float elapsed;
    private Vector3 moveVelocity;
    private Vector3 baseScale;
    private Color baseColor;
    private bool isCritical;

    void Awake()
    {
        textMesh = GetComponent<TMP_Text>();
        if (Camera.main != null) mainCamTransform = Camera.main.transform;
    }

    public void Initialize(string text, Color color, Vector3 worldPos, float scaleMult, bool critEffect, Action<FloatingTextItem> returnCallback)
    {
        textMesh.text = text;
        baseColor = color;
        textMesh.color = baseColor;

        transform.position = worldPos + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 1.4f, UnityEngine.Random.Range(-0.35f, 0.35f));
        baseScale = Vector3.one * scaleMult;
        transform.localScale = baseScale;

        isCritical = critEffect;
        duration = isCritical ? 1.15f : 0.85f;
        elapsed = 0f;
        moveVelocity = new Vector3(0f, isCritical ? 1.8f : 1.3f, 0f);
        onReturnToPool = returnCallback;

        gameObject.SetActive(true);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            gameObject.SetActive(false);
            onReturnToPool?.Invoke(this);
            return;
        }

        float progress = elapsed / duration;
        transform.position += moveVelocity * (1f - progress * 0.5f) * Time.deltaTime;

        if (isCritical && progress < 0.25f)
        {
            float pop = Mathf.Sin((progress / 0.25f) * Mathf.PI) * 0.35f;
            transform.localScale = baseScale * (1f + pop);
        }
        else
        {
            transform.localScale = baseScale;
        }

        if (progress > 0.6f)
        {
            float alpha = Mathf.Lerp(1f, 0f, (progress - 0.6f) / 0.4f);
            textMesh.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }

        if (mainCamTransform != null) transform.rotation = mainCamTransform.rotation;
    }
}
