using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Creates enchanted forest fireflies, drifting motes and glow points that follow the time of day.</summary>
public sealed class EnchantedForestEffects : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private LightingManager lightingManager;
    [SerializeField] private Transform playerTarget;

    [Header("Ambient Particles")]
    [SerializeField, Min(1f)] private float effectAreaRadius = 20f;
    [SerializeField, Min(0f)] private float particleVolumeHeight = 8f;
    [SerializeField, Min(0f)] private float fireflyRateAtNight = 16f;
    [SerializeField, Min(0f)] private float moteRateAtNight = 9f;
    [SerializeField, Min(0f)] private float eveningIntensity = 0.2f;

    [Header("Floating Glow Lights")]
    [SerializeField, Range(1, 8)] private int glowLightCount = 5;
    [SerializeField, Min(0f)] private float glowLightIntensity = 0.65f;
    [SerializeField, Min(0.1f)] private float glowLightRange = 5f;
    [SerializeField, Min(0.1f)] private float transitionSeconds = 2f;

    private readonly List<Light> glowLights = new List<Light>();
    private readonly List<Vector3> glowLightOffsets = new List<Vector3>();
    private readonly List<float> glowLightPhases = new List<float>();
    private ParticleSystem fireflies;
    private ParticleSystem motes;
    private Material particleMaterial;
    private Texture2D glowTexture;
    private float targetGlow;
    private float currentGlow;

    private void Start()
    {
        ResolveReferences();
        CreateParticleMaterial();
        CreateAmbientParticles();
        CreateGlowLights();

        if (lightingManager != null)
        {
            lightingManager.PeriodChanged += HandlePeriodChanged;
            HandlePeriodChanged(lightingManager.CurrentPeriod);
        }
    }

    private void Update()
    {
        if (playerTarget == null)
            ResolvePlayer();

        if (playerTarget != null)
            transform.position = playerTarget.position;

        currentGlow = Mathf.MoveTowards(
            currentGlow,
            targetGlow,
            Time.unscaledDeltaTime / Mathf.Max(0.1f, transitionSeconds));

        UpdateParticleEmission(fireflies, fireflyRateAtNight);
        UpdateParticleEmission(motes, moteRateAtNight);
        UpdateGlowLights();
    }

    private void ResolveReferences()
    {
        if (lightingManager == null)
            lightingManager = FindObjectOfType<LightingManager>();
        ResolvePlayer();
    }

    private void ResolvePlayer()
    {
        if (playerTarget != null)
            return;

        PlayerMovement player = FindObjectOfType<PlayerMovement>();
        if (player != null)
            playerTarget = player.transform;
    }

    private void HandlePeriodChanged(LightingManager.TimePeriod period)
    {
        targetGlow = period switch
        {
            LightingManager.TimePeriod.Day => 0f,
            LightingManager.TimePeriod.Evening => eveningIntensity,
            _ => 1f
        };
    }

    private void CreateParticleMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
        {
            Debug.LogWarning("Could not find a particle shader for enchanted forest effects.", this);
            return;
        }

        particleMaterial = new Material(shader)
        {
            name = "Enchanted Forest Particle Material",
            renderQueue = (int)RenderQueue.Transparent
        };

        glowTexture = CreateSoftGlowTexture();
        if (particleMaterial.HasProperty("_BaseMap"))
            particleMaterial.SetTexture("_BaseMap", glowTexture);
        else if (particleMaterial.HasProperty("_MainTex"))
            particleMaterial.SetTexture("_MainTex", glowTexture);

        if (particleMaterial.HasProperty("_BaseColor"))
            particleMaterial.SetColor("_BaseColor", Color.white);
        if (particleMaterial.HasProperty("_Color"))
            particleMaterial.SetColor("_Color", Color.white);
        if (particleMaterial.HasProperty("_Blend"))
            particleMaterial.SetFloat("_Blend", 2f);
        if (particleMaterial.HasProperty("_Surface"))
            particleMaterial.SetFloat("_Surface", 1f);
        particleMaterial.EnableKeyword("_EMISSION");
    }

    private Texture2D CreateSoftGlowTexture()
    {
        const int textureSize = 32;
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, true)
        {
            name = "Enchanted Forest Soft Glow",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dx = (x + 0.5f) / textureSize * 2f - 1f;
                float dy = (y + 0.5f) / textureSize * 2f - 1f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 1f - Mathf.SmoothStep(0.15f, 1f, distance);
                pixels[y * textureSize + x] = new Color(1f, 1f, 1f, alpha * alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void CreateAmbientParticles()
    {
        fireflies = CreateParticleSystem(
            "Fireflies - warm golden lights",
            new Color(0.75f, 1f, 0.36f),
            new Color(1f, 0.78f, 0.28f),
            0.1f,
            0.2f,
            5f,
            9f,
            0.08f,
            0.24f,
            0.18f);

        motes = CreateParticleSystem(
            "Arcane Motes - cyan pollen",
            new Color(0.28f, 0.9f, 1f),
            new Color(0.72f, 0.45f, 1f),
            0.045f,
            0.11f,
            4f,
            7f,
            0.12f,
            0.32f,
            0.28f);
    }

    private ParticleSystem CreateParticleSystem(
        string objectName,
        Color colorA,
        Color colorB,
        float minimumSize,
        float maximumSize,
        float minimumLifetime,
        float maximumLifetime,
        float minimumSpeed,
        float maximumSpeed,
        float noiseStrength)
    {
        GameObject particleObject = new GameObject(objectName);
        particleObject.transform.SetParent(transform, false);
        particleObject.transform.localPosition = new Vector3(0f, particleVolumeHeight * 0.5f, 0f);

        ParticleSystem system = particleObject.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minimumLifetime, maximumLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minimumSpeed, maximumSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minimumSize, maximumSize);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = -0.015f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = effectAreaRadius;
        shape.radiusThickness = 0.15f;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        ParticleSystem.NoiseModule noise = system.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = 0.22f;
        noise.scrollSpeed = 0.15f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGradient = new Gradient();
        fadeGradient.SetKeys(
            new[]
            {
                new GradientColorKey(colorA, 0f),
                new GradientColorKey(colorB, 0.5f),
                new GradientColorKey(colorA, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f, 0.18f),
                new GradientAlphaKey(0.75f, 0.78f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fadeGradient);

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = system.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve pulse = new AnimationCurve(
            new Keyframe(0f, 0.25f),
            new Keyframe(0.25f, 1f),
            new Keyframe(0.7f, 0.75f),
            new Keyframe(1f, 0.15f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, pulse);

        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (particleMaterial != null)
            renderer.sharedMaterial = particleMaterial;

        return system;
    }

    private void CreateGlowLights()
    {
        Color[] glowColors =
        {
            new Color(0.55f, 1f, 0.35f),
            new Color(0.25f, 0.85f, 1f),
            new Color(1f, 0.72f, 0.28f),
            new Color(0.68f, 0.42f, 1f),
            new Color(0.35f, 1f, 0.82f),
            new Color(1f, 0.48f, 0.3f),
            new Color(0.72f, 1f, 0.48f),
            new Color(0.45f, 0.7f, 1f)
        };

        for (int i = 0; i < glowLightCount; i++)
        {
            GameObject glowObject = new GameObject($"Floating Glow {i + 1:00}");
            glowObject.transform.SetParent(transform, false);

            Light glow = glowObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = glowColors[i % glowColors.Length];
            glow.range = glowLightRange;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;

            Vector2 horizontalOffset = Random.insideUnitCircle * effectAreaRadius * 0.65f;
            glowLights.Add(glow);
            glowLightOffsets.Add(new Vector3(horizontalOffset.x, Random.Range(2f, 9f), horizontalOffset.y));
            glowLightPhases.Add(Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private void UpdateParticleEmission(ParticleSystem system, float nightRate)
    {
        if (system == null)
            return;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = nightRate * currentGlow;

        if (currentGlow <= 0.01f)
        {
            if (system.isPlaying)
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return;
        }

        if (!system.isPlaying)
            system.Play(true);
    }

    private void UpdateGlowLights()
    {
        for (int i = 0; i < glowLights.Count; i++)
        {
            Light glow = glowLights[i];
            if (glow == null)
                continue;

            glow.intensity = glowLightIntensity * currentGlow *
                             (0.82f + Mathf.Sin(Time.unscaledTime * 1.7f + glowLightPhases[i]) * 0.18f);
            glow.enabled = currentGlow > 0.01f;
            glow.transform.localPosition = glowLightOffsets[i] +
                Vector3.up * Mathf.Sin(Time.unscaledTime * 0.8f + glowLightPhases[i]) * 0.45f;
        }
    }

    private void OnDestroy()
    {
        if (lightingManager != null)
            lightingManager.PeriodChanged -= HandlePeriodChanged;

        if (particleMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(particleMaterial);
            else
                DestroyImmediate(particleMaterial);
        }

        if (glowTexture != null)
        {
            if (Application.isPlaying)
                Destroy(glowTexture);
            else
                DestroyImmediate(glowTexture);
        }
    }
}
