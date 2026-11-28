using System;
using UnityEngine;

public class LightingManager : MonoBehaviour
{
    public enum TimePeriod
    {
        Day,
        Evening,
        Night
    }

    [Header("Lighting")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private LightingPreset preset;
    [SerializeField, Range(0f, 24f)] private float timeOfDay = 7f;

    [Header("Time")]
    [SerializeField, Min(0.01f), Tooltip("Real-time seconds for one complete 24-hour cycle at speed 1.")]
    private float cycleDurationSeconds = 24f;
    [SerializeField, Min(0.01f)] private float lightingUpdateInterval = 0.05f;

    [Header("Wwise")]
    [SerializeField] private AK.Wwise.RTPC timeRTPC;

    private float lightingUpdateTimer;
    private float wwiseUpdateTimer;

    public float TimeOfDay => timeOfDay;
    public float TimeScale { get; private set; } = 1f;
    public TimePeriod CurrentPeriod { get; private set; }
    public event Action<float> TimeChanged;
    public event Action<TimePeriod> PeriodChanged;

    private void Start()
    {
        RefreshTimeState(true);
        UpdateLighting();
        UpdateWwiseTime();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        AdvanceTimeOfDay();

        wwiseUpdateTimer += Time.deltaTime;
        if (wwiseUpdateTimer >= 0.1f)
        {
            wwiseUpdateTimer = 0f;
            UpdateWwiseTime();
        }

        lightingUpdateTimer += Time.deltaTime;
        if (lightingUpdateTimer >= lightingUpdateInterval)
        {
            lightingUpdateTimer = 0f;
            UpdateLighting();
        }
    }

    private void AdvanceTimeOfDay()
    {
        float safeCycleDuration = Mathf.Max(0.01f, cycleDurationSeconds);
        float hoursPerSecond = 24f / safeCycleDuration;
        timeOfDay = Mathf.Repeat(timeOfDay + hoursPerSecond * TimeScale * Time.deltaTime, 24f);
        RefreshTimeState(false);
    }

    private void RefreshTimeState(bool forceNotify)
    {
        TimePeriod newPeriod = GetPeriod(timeOfDay);
        bool periodChanged = newPeriod != CurrentPeriod;
        CurrentPeriod = newPeriod;

        if (forceNotify || periodChanged)
            PeriodChanged?.Invoke(CurrentPeriod);

        TimeChanged?.Invoke(timeOfDay);
        if (forceNotify)
            UpdateWwiseTime();
    }

    private static TimePeriod GetPeriod(float hour)
    {
        // Day: 05:00-13:00. Evening: 13:00-21:00. Night: 21:00-05:00.
        if (hour >= 5f && hour < 13f)
            return TimePeriod.Day;
        if (hour >= 13f && hour < 21f)
            return TimePeriod.Evening;
        return TimePeriod.Night;
    }

    public void SetTimeScale(float value)
    {
        TimeScale = Mathf.Max(0.01f, value);
    }

    public void SetTimeOfDay(float hour)
    {
        timeOfDay = Mathf.Repeat(hour, 24f);
        RefreshTimeState(true);
        UpdateLighting();
    }

    public static string FormatTime(float hour)
    {
        int totalMinutes = Mathf.FloorToInt(Mathf.Repeat(hour, 24f) * 60f);
        return $"{totalMinutes / 60:00}:{totalMinutes % 60:00}";
    }

    private void UpdateWwiseTime()
    {
        if (timeRTPC != null)
            timeRTPC.SetGlobalValue(timeOfDay);
    }

    private void UpdateLighting()
    {
        if (preset == null)
            return;

        float timePercent = timeOfDay / 24f;
        RenderSettings.ambientLight = preset.AmbientColor.Evaluate(timePercent);
        RenderSettings.fogColor = preset.FogColor.Evaluate(timePercent);

        if (directionalLight != null)
        {
            directionalLight.color = preset.DirectionalColor.Evaluate(timePercent);
            directionalLight.transform.rotation = Quaternion.Euler(
                (timePercent * 360f) - 90f,
                170f,
                0f);
        }
    }

    private void OnValidate()
    {
        cycleDurationSeconds = Mathf.Max(0.01f, cycleDurationSeconds);
        lightingUpdateInterval = Mathf.Max(0.01f, lightingUpdateInterval);

        if (directionalLight == null && RenderSettings.sun != null)
            directionalLight = RenderSettings.sun;

        if (preset != null)
            UpdateLighting();
    }
}
