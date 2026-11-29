using UnityEngine;

public enum FootstepSurfaceType
{
    Dirt,
    Grass,
    Gravel,
    Rock,
    Water
}

/// <summary>Overrides TerrainLayer detection for a marked surface volume.</summary>
[RequireComponent(typeof(Collider))]
public class FootstepSurface : MonoBehaviour
{
    [SerializeField] private FootstepSurfaceType surfaceType = FootstepSurfaceType.Gravel;

    public FootstepSurfaceType SurfaceType => surfaceType;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }
}
