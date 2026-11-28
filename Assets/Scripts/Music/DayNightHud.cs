using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DayNightHud : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LightingManager lightingManager;
    [SerializeField] private Image periodImage;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text multiplierText;

    [Header("Period Sprites")]
    [SerializeField] private Sprite daySprite;
    [SerializeField] private Sprite eveningSprite;
    [SerializeField] private Sprite nightSprite;

    [Header("Time Speeds")]
    [SerializeField] private float[] timeScales = { 1f, 2f, 4f, 0.25f, 0.5f };
    [SerializeField] private KeyCode speedKey = KeyCode.Q;

    private int currentScaleIndex;
    private LightingManager subscribedManager;

    private void Awake()
    {
        if (lightingManager == null)
            lightingManager = FindObjectOfType<LightingManager>();
    }

    private void OnEnable()
    {
        Subscribe();
        RefreshAll();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (lightingManager == null || timeScales == null || timeScales.Length == 0)
            return;

        if (!Input.GetKeyDown(speedKey))
            return;

        currentScaleIndex = (currentScaleIndex + 1) % timeScales.Length;
        lightingManager.SetTimeScale(timeScales[currentScaleIndex]);
        UpdateMultiplier(lightingManager.TimeScale);
    }

    private void Subscribe()
    {
        if (lightingManager == null)
            return;

        subscribedManager = lightingManager;
        subscribedManager.TimeChanged += UpdateTime;
        subscribedManager.PeriodChanged += UpdatePeriodImage;
    }

    private void Unsubscribe()
    {
        if (subscribedManager == null)
            return;

        subscribedManager.TimeChanged -= UpdateTime;
        subscribedManager.PeriodChanged -= UpdatePeriodImage;
        subscribedManager = null;
    }

    private void RefreshAll()
    {
        if (lightingManager == null)
            return;

        UpdateTime(lightingManager.TimeOfDay);
        UpdatePeriodImage(lightingManager.CurrentPeriod);
        UpdateMultiplier(lightingManager.TimeScale);
    }

    private void UpdateTime(float hour)
    {
        if (timeText != null && lightingManager != null)
            timeText.text = LightingManager.FormatTime(hour);
    }

    private void UpdatePeriodImage(LightingManager.TimePeriod period)
    {
        if (periodImage == null)
            return;

        switch (period)
        {
            case LightingManager.TimePeriod.Day:
                periodImage.sprite = daySprite;
                break;
            case LightingManager.TimePeriod.Evening:
                periodImage.sprite = eveningSprite;
                break;
            default:
                periodImage.sprite = nightSprite;
                break;
        }

        periodImage.enabled = periodImage.sprite != null;
    }

    private void UpdateMultiplier(float value)
    {
        if (multiplierText != null)
            multiplierText.text = $"x{value:0.##}";
    }
}
