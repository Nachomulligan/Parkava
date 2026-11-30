using UnityEngine;
using HealthSystem;

[DisallowMultipleComponent]
public sealed class LowHealthScreenEffect : MonoBehaviour
{
    [Header("Umbrales de vida")]
    [SerializeField, Min(1)] private int lowHealthThreshold = 70;
    [SerializeField, Min(1)] private int criticalHealthThreshold = 40;

    [Header("Efecto rojo")]
    [SerializeField] private Color lowHealthColor = new Color(0.72f, 0.04f, 0.04f, 1f);
    [SerializeField, Range(0f, 1f)] private float lowHealthVignetteAlpha = 0.22f;
    [SerializeField, Range(0f, 1f)] private float criticalVignetteAlpha = 0.48f;

    [Header("Destello de curacion")]
    [SerializeField] private Color healingColor = new Color(0.12f, 0.9f, 0.28f, 1f);
    [SerializeField, Min(0.05f)] private float healingEffectDuration = 0.9f;
    [SerializeField, Min(0f)] private float healingHoldDuration = 0.25f;
    [SerializeField, Range(0f, 1f)] private float healingVignetteAlpha = 0.32f;

    [Header("Transicion")]
    [SerializeField, Min(0.1f)] private float transitionSpeed = 4f;
    [SerializeField] private LowHealthVignetteGraphic vignette;

    private IHealth health;
    private float healingElapsed = float.PositiveInfinity;
    private Color targetVignetteColor = Color.clear;
    private float targetVignetteAlpha;

    private void Awake()
    {
        if (vignette == null)
            vignette = GetComponentInChildren<LowHealthVignetteGraphic>(true);

        if (vignette != null)
        {
            vignette.raycastTarget = false;
            vignette.color = Color.clear;
        }
    }

    private void Update()
    {
        if (healingElapsed < healingEffectDuration)
        {
            healingElapsed += Time.unscaledDeltaTime;
            ApplyHealingTargets();
        }
        else
        {
            ApplyHealthTargets();
        }

        if (vignette != null)
        {
            Color color = Color.Lerp(vignette.color, targetVignetteColor, transitionSpeed * Time.unscaledDeltaTime);
            color.a = Mathf.MoveTowards(vignette.color.a, targetVignetteAlpha, transitionSpeed * Time.unscaledDeltaTime);
            vignette.color = color;
        }
    }

    public void Bind(IHealth playerHealth)
    {
        if (health == playerHealth)
            return;

        Unbind();
        health = playerHealth;
        if (health == null)
        {
            ApplyHealthTargets();
            return;
        }

        health.OnHealthChanged += HandleHealthChanged;
        ApplyHealthTargets();
    }

    public void Unbind()
    {
        if (health != null)
            health.OnHealthChanged -= HandleHealthChanged;

        health = null;
        healingElapsed = float.PositiveInfinity;
        targetVignetteColor = Color.clear;
        targetVignetteAlpha = 0f;
    }

    private void HandleHealthChanged(int previousHealth, int currentHealth, int maximumHealth)
    {
        if (currentHealth > previousHealth)
            healingElapsed = 0f;

        if (healingElapsed >= healingEffectDuration)
            ApplyHealthTargets();
    }

    private void ApplyHealthTargets()
    {
        if (health == null)
        {
            targetVignetteColor = Color.clear;
            targetVignetteAlpha = 0f;
            return;
        }

        int currentHealth = health.GetCurrentHealth();
        int maximumHealth = health.GetMaxHealth();
        int scaledLowThreshold = maximumHealth == 100
            ? lowHealthThreshold
            : Mathf.RoundToInt(maximumHealth * (lowHealthThreshold / 100f));
        int scaledCriticalThreshold = maximumHealth == 100
            ? criticalHealthThreshold
            : Mathf.RoundToInt(maximumHealth * (criticalHealthThreshold / 100f));

        if (currentHealth >= scaledLowThreshold || currentHealth <= 0)
        {
            targetVignetteColor = Color.clear;
            targetVignetteAlpha = 0f;
            return;
        }

        targetVignetteColor = lowHealthColor;
        if (currentHealth < scaledCriticalThreshold)
        {
            float severity = Mathf.InverseLerp(scaledCriticalThreshold, 0f, currentHealth);
            targetVignetteAlpha = Mathf.Lerp(lowHealthVignetteAlpha, criticalVignetteAlpha, severity);
        }
        else
        {
            targetVignetteAlpha = lowHealthVignetteAlpha;
        }
    }

    private void ApplyHealingTargets()
    {
        float fadeDuration = Mathf.Max(0.01f, healingEffectDuration - healingHoldDuration);
        float fade = healingElapsed <= healingHoldDuration
            ? 1f
            : 1f - Mathf.Clamp01((healingElapsed - healingHoldDuration) / fadeDuration);

        targetVignetteColor = healingColor;
        targetVignetteAlpha = healingVignetteAlpha * fade;
    }

    private void OnDestroy() => Unbind();
}
