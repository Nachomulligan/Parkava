using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the Demo music event and its two Wwise state groups.</summary>
public sealed class DemoInteractiveMusicManager : MonoBehaviour
{
    public static DemoInteractiveMusicManager Instance { get; private set; }

    private const uint GameplayGroup = 622656662;
    private const uint GameplayExploring = 1823678183;
    private const uint GameplayCombat = 2764240573;
    private const uint GameplayMenu = 2607556080;
    private const uint PlayerGroup = 2804678473;
    private const uint PlayerAlive = 655265632;
    private const uint PlayerDead = 2044049779;
    private const uint GameplayMusicEvent = 2585308549;
    private const uint MusicVolumeParameterId = 3891337659;

    [Header("Music Volume by Time Period")]
    [SerializeField, Range(0f, 1f)] private float dayMusicMultiplier = 1f;
    [SerializeField, Range(0f, 1f)] private float eveningMusicMultiplier = 0.75f;
    [SerializeField, Range(0f, 1f)] private float nightMusicMultiplier = 0.55f;
    [SerializeField, Min(0.1f)] private float musicVolumeTransitionSeconds = 5f;

    private readonly HashSet<CombatMusicTrigger> activeCombatZones = new HashSet<CombatMusicTrigger>();
    private LightingManager lightingManager;
    private bool isDead;
    private bool isPaused;
    private bool wasCombatBeforePause;
    private bool hasObservedTimePeriod;
    private LightingManager.TimePeriod observedTimePeriod;
    private bool musicPosted;
    private bool wwiseWarningSent;
    private float musicBaseVolume = 100f;
    private float currentMusicMultiplier = 1f;
    private float targetMusicMultiplier = 1f;
    private float musicMultiplierVelocity;
    private float savedMusicMultiplier = 1f;
    private float lastAppliedMusicVolume = -1f;
    private bool wasInDemoScene;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        lightingManager = FindObjectOfType<LightingManager>();
        StartCoroutine(InitializeWwise());
    }

    private void Update()
    {
        bool isInDemoScene = SceneManager.GetActiveScene().name == "DEMO";
        if (!isInDemoScene)
        {
            if (wasInDemoScene)
            {
                isPaused = false;
                currentMusicMultiplier = 1f;
                targetMusicMultiplier = 1f;
                musicMultiplierVelocity = 0f;
                hasObservedTimePeriod = false;
                ApplyMusicVolume(musicBaseVolume, true);
            }

            wasInDemoScene = false;
            return;
        }

        wasInDemoScene = true;
        if (lightingManager == null)
            lightingManager = FindObjectOfType<LightingManager>();

        UpdateMusicMultiplierTarget();

        if (isPaused)
            return;

        currentMusicMultiplier = Mathf.SmoothDamp(
            currentMusicMultiplier,
            targetMusicMultiplier,
            ref musicMultiplierVelocity,
            musicVolumeTransitionSeconds,
            Mathf.Infinity,
            Time.unscaledDeltaTime);

        ApplyEffectiveMusicVolume();
    }

    private IEnumerator InitializeWwise()
    {
        float waitTime = 0f;
        while (!AkSoundEngine.IsInitialized())
        {
            if (!wwiseWarningSent && waitTime >= 10f)
            {
                Debug.LogWarning("[Demo Music] Waiting for Wwise initialization before starting MS_Gameplay.", this);
                wwiseWarningSent = true;
            }

            waitTime += Time.unscaledDeltaTime;
            yield return null;
        }

        ApplyStates();
        ApplyMusicVolume(isPaused ? musicBaseVolume : musicBaseVolume * currentMusicMultiplier, true);
        if (!musicPosted)
        {
            AkSoundEngine.PostEvent(GameplayMusicEvent, gameObject);
            musicPosted = true;
        }
    }

    public void EnterCombatZone(CombatMusicTrigger zone)
    {
        if (isDead || zone == null || !activeCombatZones.Add(zone))
            return;

        ApplyGameplayState();
    }

    public void ExitCombatZone(CombatMusicTrigger zone)
    {
        if (zone == null || !activeCombatZones.Remove(zone) || isDead)
            return;

        ApplyGameplayState();
    }

    public void SetPlayerDead()
    {
        if (isDead)
            return;

        isDead = true;
        SetWwiseState(PlayerGroup, PlayerDead);
    }

    public void PauseGameplayMusic()
    {
        if (isDead || isPaused)
            return;

        wasCombatBeforePause = activeCombatZones.Count > 0;
        savedMusicMultiplier = currentMusicMultiplier;
        isPaused = true;
        ApplyGameplayState();
        ApplyMusicVolume(musicBaseVolume, true);
    }

    public void ResumeGameplayMusic()
    {
        if (!isPaused)
            return;

        isPaused = false;
        currentMusicMultiplier = savedMusicMultiplier;
        musicMultiplierVelocity = 0f;
        SetWwiseState(GameplayGroup, wasCombatBeforePause ? GameplayCombat : GameplayExploring);
        ApplyEffectiveMusicVolume(true);
    }

    public void SetMusicBaseVolume(float volumePercent)
    {
        musicBaseVolume = Mathf.Clamp(volumePercent, 0f, 100f);
        if (isPaused)
            ApplyMusicVolume(musicBaseVolume, true);
        else
            ApplyEffectiveMusicVolume(true);
    }

    /// <summary>Restores states for a new run without reposting MS_Gameplay.</summary>
    public void ResetForRestart()
    {
        isDead = false;
        isPaused = false;
        wasCombatBeforePause = false;
        currentMusicMultiplier = GetMultiplierForPeriod(lightingManager != null
            ? lightingManager.CurrentPeriod
            : LightingManager.TimePeriod.Day);
        targetMusicMultiplier = currentMusicMultiplier;
        musicMultiplierVelocity = 0f;
        hasObservedTimePeriod = false;
        activeCombatZones.Clear();
        ApplyStates();
        ApplyEffectiveMusicVolume(true);
    }

    private void ApplyStates()
    {
        SetWwiseState(PlayerGroup, PlayerAlive);
        ApplyGameplayState();
    }

    private void ApplyGameplayState()
    {
        uint stateId = isPaused
            ? GameplayMenu
            : activeCombatZones.Count > 0 ? GameplayCombat : GameplayExploring;
        SetWwiseState(GameplayGroup, stateId);
    }

    private void UpdateMusicMultiplierTarget()
    {
        if (lightingManager == null)
            return;

        LightingManager.TimePeriod currentPeriod = lightingManager.CurrentPeriod;
        if (hasObservedTimePeriod && currentPeriod == observedTimePeriod)
            return;

        hasObservedTimePeriod = true;
        observedTimePeriod = currentPeriod;
        targetMusicMultiplier = GetMultiplierForPeriod(currentPeriod);
    }

    private float GetMultiplierForPeriod(LightingManager.TimePeriod period)
    {
        switch (period)
        {
            case LightingManager.TimePeriod.Evening:
                return eveningMusicMultiplier;
            case LightingManager.TimePeriod.Night:
                return nightMusicMultiplier;
            default:
                return dayMusicMultiplier;
        }
    }

    private void ApplyEffectiveMusicVolume(bool force = false)
    {
        ApplyMusicVolume(musicBaseVolume * currentMusicMultiplier, force);
    }

    private void ApplyMusicVolume(float volumePercent, bool force = false)
    {
        if (!AkSoundEngine.IsInitialized())
            return;

        float clampedVolume = Mathf.Clamp(volumePercent, 0f, 100f);
        if (!force && Mathf.Abs(lastAppliedMusicVolume - clampedVolume) < 0.05f)
            return;

        AKRESULT result = AkSoundEngine.SetRTPCValue(MusicVolumeParameterId, clampedVolume);
        if (result == AKRESULT.AK_Success)
            lastAppliedMusicVolume = clampedVolume;
        else
            Debug.LogWarning($"Could not set Wwise music volume: {result}.", this);
    }

    private void SetWwiseState(uint groupId, uint stateId)
    {
        if (!AkSoundEngine.IsInitialized())
            return;

        AkSoundEngine.SetState(groupId, stateId);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
