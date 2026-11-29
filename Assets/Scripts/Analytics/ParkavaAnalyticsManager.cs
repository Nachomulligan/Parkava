using UnityEngine;

/// <summary>
/// Unity Analytics is intentionally disabled for this project.
/// This component remains as a no-op so existing scene references stay valid.
/// </summary>
public class ParkavaAnalyticsManager : MonoBehaviour
{
    private void Awake()
    {
        enabled = false;
    }
}
