using UnityEngine;
using System.Collections.Generic;

public class FloorHazard : MonoBehaviour
{
    [SerializeField, Min(0)] private int damage = 33;
    private readonly HashSet<int> collidersAlreadyHit = new HashSet<int>();

    private void OnTriggerEnter(Collider other)
    {
        Character character = other.GetComponentInParent<Character>();
        if (character == null || !collidersAlreadyHit.Add(other.GetInstanceID()))
            return;

        character.TakeDamage(damage, "floor_hazard");
    }

    private void OnTriggerExit(Collider other)
    {
        collidersAlreadyHit.Remove(other.GetInstanceID());
    }
}
