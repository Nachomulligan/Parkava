using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Switches the Wwise environment state and ambience while the player is inside a cave.
/// Place this component on a trigger volume and assign the two AkEvent sources in the Inspector.
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class CaveAudioStateTrigger : MonoBehaviour
{
    private const uint StateSetGroupId = 750250976;
    private const uint CaveStateId = 4122393694;
    private const uint NoneStateId = 748895195;

    [Header("Ambience")]
    [SerializeField] private AkEvent outsideAmbience;
    [SerializeField] private AkEvent caveAmbience;
    [SerializeField, Min(0f)] private float transitionDuration = 1f;

    [Header("Player Filter")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool identifyPlayerByMovementComponent = true;

    private readonly HashSet<Collider> playerCollidersInside = new HashSet<Collider>();
    private bool isPlayerInside;

    private void Awake()
    {
        Collider trigger = GetComponent<Collider>();
        if (!trigger.isTrigger)
        {
            Debug.LogError($"[{nameof(CaveAudioStateTrigger)}] Collider on '{name}' must have Is Trigger enabled.", this);
            enabled = false;
            return;
        }

        if (outsideAmbience == null || caveAmbience == null)
        {
            Debug.LogWarning($"[{nameof(CaveAudioStateTrigger)}] Assign both ambience AkEvent components in the Inspector.", this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerCollider(other) || !playerCollidersInside.Add(other))
            return;

        if (isPlayerInside)
            return;

        isPlayerInside = true;
        SetState(CaveStateId);
        SwitchAmbience(outsideAmbience, caveAmbience);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playerCollidersInside.Remove(other) || playerCollidersInside.Count > 0)
            return;

        isPlayerInside = false;
        SetState(NoneStateId);
        SwitchAmbience(caveAmbience, outsideAmbience);
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (identifyPlayerByMovementComponent && other.GetComponentInParent<PlayerMovement>() != null)
            return true;

        return !string.IsNullOrWhiteSpace(playerTag) && other.gameObject.tag == playerTag;
    }

    private void SwitchAmbience(AkEvent ambienceToStop, AkEvent ambienceToPlay)
    {
        int transitionMilliseconds = Mathf.RoundToInt(transitionDuration * 1000f);

        if (ambienceToStop != null)
            ambienceToStop.Stop(transitionMilliseconds);

        if (ambienceToPlay != null)
            ambienceToPlay.HandleEvent(ambienceToPlay.gameObject);
    }

    private void SetState(uint stateId)
    {
        AKRESULT result = AkSoundEngine.SetState(StateSetGroupId, stateId);
        if (result != AKRESULT.AK_Success)
            Debug.LogWarning($"[{nameof(CaveAudioStateTrigger)}] Wwise SetState failed: {result}.", this);
    }

    private void OnDisable()
    {
        if (!isPlayerInside)
            return;

        isPlayerInside = false;
        playerCollidersInside.Clear();
        SetState(NoneStateId);
        SwitchAmbience(caveAmbience, outsideAmbience);
    }
}
