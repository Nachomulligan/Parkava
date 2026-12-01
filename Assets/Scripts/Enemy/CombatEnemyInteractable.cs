using System.Collections;
using UnityEngine;

/// <summary>Lets the player end this enemy's combat encounter with the interact key.</summary>
public sealed class CombatEnemyInteractable : MonoBehaviour, IInteractable
{
    private const uint EnemyDeathEventId = 1853332835;
    [SerializeField, Min(0f)] private float destroyDelayAfterDeathSound = 1f;

    public InteractionPriority InteractionPriority => InteractionPriority.High;

    private bool hasBeenInteractedWith;

    public void Interact()
    {
        if (hasBeenInteractedWith)
            return;

        hasBeenInteractedWith = true;

        if (AkSoundEngine.IsInitialized())
            AkSoundEngine.PostEvent(EnemyDeathEventId, gameObject);

        // End combat immediately, while keeping the enemy GameObject alive briefly
        // so Wwise has time to play the positional death sound from this emitter.
        foreach (CombatMusicTrigger combatTrigger in GetComponentsInChildren<CombatMusicTrigger>(true))
            combatTrigger.enabled = false;

        StartCoroutine(DestroyAfterDeathSound());
    }

    private IEnumerator DestroyAfterDeathSound()
    {
        if (destroyDelayAfterDeathSound > 0f)
            yield return new WaitForSeconds(destroyDelayAfterDeathSound);

        Destroy(gameObject);
    }
}
