using UnityEngine;

/// <summary>Restores a configurable amount of player health on trigger contact.</summary>
[RequireComponent(typeof(Collider))]
public class Healable : MonoBehaviour
{
    [SerializeField, Min(0)] private int healAmount = 33;
    [SerializeField] private bool playEatEvent = true;
    private const uint EatEventId = 92406833;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponentInParent<Character>();
        if (character == null || healAmount <= 0)
            return;

        int previousHealth = character.CurrentHealth;
        character.Heal(healAmount);

        if (character.CurrentHealth > previousHealth && playEatEvent && AkSoundEngine.IsInitialized())
            AkSoundEngine.PostEvent(EatEventId, character.gameObject);
    }
}
