using UnityEngine;

/// <summary>Restores a configurable amount of player health on trigger contact.</summary>
[RequireComponent(typeof(Collider))]
public class Healable : MonoBehaviour
{
    [SerializeField, Min(0)] private int healAmount = 33;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponentInParent<Character>();
        if (character != null)
            character.Heal(healAmount);
    }
}
