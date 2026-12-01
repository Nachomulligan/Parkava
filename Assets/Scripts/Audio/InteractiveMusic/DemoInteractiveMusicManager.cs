using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    private readonly HashSet<CombatMusicTrigger> activeCombatZones = new HashSet<CombatMusicTrigger>();
    private bool isDead;
    private bool isPaused;
    private bool wasCombatBeforePause;
    private bool musicPosted;
    private bool wwiseWarningSent;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        StartCoroutine(InitializeWwise());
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
        isPaused = true;
        ApplyGameplayState();
    }

    public void ResumeGameplayMusic()
    {
        if (!isPaused)
            return;

        isPaused = false;
        SetWwiseState(GameplayGroup, wasCombatBeforePause ? GameplayCombat : GameplayExploring);
    }

    /// <summary>Restores states for a new run without reposting MS_Gameplay.</summary>
    public void ResetForRestart()
    {
        isDead = false;
        isPaused = false;
        wasCombatBeforePause = false;
        activeCombatZones.Clear();
        ApplyStates();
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
