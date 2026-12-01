using System.Collections.Generic;
using UnityEngine;

/// <summary>Put this on a trigger collider to switch the Demo music to Combat.</summary>
[RequireComponent(typeof(Collider))]
public sealed class CombatMusicTrigger : MonoBehaviour
{
    private readonly HashSet<Collider> playerColliders = new HashSet<Collider>();
    private DemoInteractiveMusicManager manager;

    private void Awake()
    {
        Collider trigger = GetComponent<Collider>();
        if (!trigger.isTrigger)
            Debug.LogWarning("CombatMusicTrigger needs a Collider with Is Trigger enabled.", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Character>() == null || !playerColliders.Add(other))
            return;

        if (playerColliders.Count == 1)
        {
            manager = DemoInteractiveMusicManager.Instance;
            if (manager != null)
                manager.EnterCombatZone(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playerColliders.Remove(other))
            return;

        if (playerColliders.Count == 0 && manager != null)
            manager.ExitCombatZone(this);
    }

    private void OnDisable()
    {
        playerColliders.Clear();
        if (manager != null)
            manager.ExitCombatZone(this);
    }
}
