using UnityEngine;
using System.Collections.Generic;

/// <summary>Deals configurable damage to the player on trigger contact.</summary>
[RequireComponent(typeof(Collider))]
public class Damageable : MonoBehaviour
{
    [SerializeField, Min(0)] private int damage = 33;
    [SerializeField] private string deathCause = "hazard";
    private readonly HashSet<int> collidersAlreadyHit = new HashSet<int>();

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponentInParent<Character>();
        if (character == null)
            return;

        if (!collidersAlreadyHit.Add(other.GetInstanceID()))
            return;

        character.TakeDamage(damage, deathCause);
    }

    private void OnTriggerExit(Collider other)
    {
        collidersAlreadyHit.Remove(other.GetInstanceID());
    }
}
