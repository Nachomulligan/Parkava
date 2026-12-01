using UnityEngine;

/// <summary>
/// Posts the Wwise footstep event at a speed-based interval and selects the
/// Footsteps switch from the surface currently supporting the player.
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public class WwiseFootstepController : MonoBehaviour
{
    private const uint FootstepsSwitchGroupId = 2385628198;
    private const uint DirtSwitchId = 2195636714;
    private const uint GrassSwitchId = 4248645337;
    private const uint GravelSwitchId = 2185786256;
    private const uint RockSwitchId = 2144363834;
    private const uint WaterSwitchId = 2654748154;

    [Header("Wwise")]
    [SerializeField] private AK.Wwise.Event footstepEvent;
    [SerializeField] private bool playLandingFootstep = true;

    [Header("Step Timing")]
    [SerializeField, Min(0f)] private float minimumPlanarSpeed = 0.5f;
    [SerializeField, Min(0.01f)] private float referenceSpeed = 8f;
    [SerializeField, Min(0.01f)] private float stepIntervalAtReferenceSpeed = 0.45f;
    [SerializeField, Min(0.01f)] private float minimumStepInterval = 0.16f;
    [SerializeField, Min(0.01f)] private float maximumStepInterval = 0.65f;
    [SerializeField, Min(0f)] private float groundedGracePeriod = 0.12f;

    [Header("Surface Detection")]
    [SerializeField] private string waterLayerName = "Water";
    [SerializeField, Min(0.01f)] private float explicitSurfaceProbeRadius = 0.2f;
    [SerializeField, Min(1)] private int explicitSurfaceProbeCapacity = 16;
    [SerializeField, Min(0f)] private float terrainRoadProbeRadius = 0.25f;
    [SerializeField] private bool showGroundProbeGizmo = true;
    [SerializeField] private bool logSurfaceReadings = true;
    [SerializeField, Min(0.1f)] private float surfaceLogInterval = 1f;

    private PlayerMovement playerMovement;
    private float stepTimer;
    private float lastGroundedTime = float.NegativeInfinity;
    private int waterLayer;
    private Collider[] explicitSurfaceHits;
    private float nextSurfaceLogTime;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        waterLayer = LayerMask.NameToLayer(waterLayerName);
        explicitSurfaceHits = new Collider[explicitSurfaceProbeCapacity];
    }

    private void Update()
    {
        if (footstepEvent == null)
        {
            stepTimer = 0f;
            return;
        }

        bool hasGroundContact = playerMovement.IsGrounded && playerMovement.GroundCollider != null;
        if (hasGroundContact)
            lastGroundedTime = Time.time;

        if (!hasGroundContact)
        {
            // Ignore very short contact flickers on uneven terrain. Do not post while airborne.
            if (Time.time - lastGroundedTime > groundedGracePeriod)
                stepTimer = 0f;
            return;
        }

        if (playerMovement.PlanarSpeed < minimumPlanarSpeed)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer += Time.deltaTime;
        float interval = Mathf.Clamp(
            stepIntervalAtReferenceSpeed * referenceSpeed / playerMovement.PlanarSpeed,
            minimumStepInterval,
            maximumStepInterval);

        if (stepTimer < interval)
            return;

        stepTimer %= interval;
        PostFootstep();
    }

    private void PostFootstep()
    {
        PostSurfaceEvent(footstepEvent);
    }

    /// <summary>Plays the landing variation using the surface detected beneath the player.</summary>
    public void PlayLanding()
    {
        if (playLandingFootstep)
            PostSurfaceEvent(footstepEvent);
    }

    private void PostSurfaceEvent(AK.Wwise.Event audioEvent)
    {
        if (audioEvent == null || playerMovement.GroundCollider == null)
            return;

        Vector3 surfaceSamplePoint = playerMovement.GroundContactPoint;
        if (!TryGetSwitchId(playerMovement.GroundCollider, surfaceSamplePoint, out uint switchId))
            return;

        LogSurfaceReading(playerMovement.GroundCollider, surfaceSamplePoint, switchId);
        AkSoundEngine.SetSwitch(FootstepsSwitchGroupId, switchId, gameObject);
        audioEvent.Post(gameObject);
    }

    private void LogSurfaceReading(Collider groundCollider, Vector3 surfaceSamplePoint, uint switchId)
    {
        if (!logSurfaceReadings || Time.time < nextSurfaceLogTime)
            return;

        nextSurfaceLogTime = Time.time + surfaceLogInterval;
        string switchName = GetSwitchName(switchId);
        string terrainLayers = groundCollider is TerrainCollider terrainCollider
            ? GetTerrainLayerWeights(terrainCollider, surfaceSamplePoint)
            : "not a TerrainCollider";

        Debug.Log(
            $"[Footsteps] Ground={groundCollider.name}, Type={groundCollider.GetType().Name}, " +
            $"Player={playerMovement.transform.position}, Probe={surfaceSamplePoint}, " +
            $"HitPoint={playerMovement.GroundContactPoint}, Layers={terrainLayers}, Switch={switchName} ({switchId})",
            this);
    }

    private string GetTerrainLayerWeights(TerrainCollider terrainCollider, Vector3 contactPoint)
    {
        TerrainData data = terrainCollider.terrainData;
        if (data == null || data.terrainLayers == null || data.terrainLayers.Length == 0)
            return "no TerrainLayers";

        Vector3 localPoint = contactPoint - terrainCollider.transform.position;
        int x = Mathf.Clamp(
            Mathf.RoundToInt(Mathf.Clamp01(localPoint.x / data.size.x) * (data.alphamapWidth - 1)),
            0,
            data.alphamapWidth - 1);
        int y = Mathf.Clamp(
            Mathf.RoundToInt(Mathf.Clamp01(localPoint.z / data.size.z) * (data.alphamapHeight - 1)),
            0,
            data.alphamapHeight - 1);
        float[,,] weights = data.GetAlphamaps(x, y, 1, 1);
        int radiusX = Mathf.CeilToInt(terrainRoadProbeRadius / data.size.x * data.alphamapWidth);
        int radiusY = Mathf.CeilToInt(terrainRoadProbeRadius / data.size.z * data.alphamapHeight);
        int startX = Mathf.Max(0, x - radiusX);
        int startY = Mathf.Max(0, y - radiusY);
        int width = Mathf.Min(data.alphamapWidth - startX, radiusX * 2 + 1);
        int height = Mathf.Min(data.alphamapHeight - startY, radiusY * 2 + 1);
        float[,,] nearbyWeights = data.GetAlphamaps(startX, startY, width, height);

        System.Text.StringBuilder result = new System.Text.StringBuilder();
        for (int i = 0; i < data.terrainLayers.Length; i++)
        {
            if (i > 0)
                result.Append(", ");

            TerrainLayer layer = data.terrainLayers[i];
            result.Append(layer != null ? layer.name : "<missing>");
            result.Append('=');
            result.Append(weights[0, 0, i].ToString("F3"));

            if (layer != null && IsRoadLayer(layer.name))
            {
                float maxRoadWeight = 0f;
                for (int sampleY = 0; sampleY < height; sampleY++)
                {
                    for (int sampleX = 0; sampleX < width; sampleX++)
                        maxRoadWeight = Mathf.Max(maxRoadWeight, nearbyWeights[sampleY, sampleX, i]);
                }

                result.Append(" (near max=");
                result.Append(maxRoadWeight.ToString("F3"));
                result.Append(')');
            }
        }

        return result.ToString();
    }

    private string GetSwitchName(uint switchId)
    {
        if (switchId == GrassSwitchId) return "GRASS";
        if (switchId == GravelSwitchId) return "GRAVEL";
        if (switchId == RockSwitchId) return "ROCK";
        if (switchId == WaterSwitchId) return "WATER";
        if (switchId == DirtSwitchId) return "DIRT";
        return "UNKNOWN";
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGroundProbeGizmo)
            return;

        PlayerMovement movement = playerMovement != null ? playerMovement : GetComponent<PlayerMovement>();
        if (movement == null)
            return;

        Vector3 probeOrigin = movement.GroundProbePosition + Vector3.up * movement.GroundProbeStartOffset;
        Vector3 probeEnd = probeOrigin + Vector3.down * movement.GroundProbeDistance;

        Gizmos.color = movement.IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(probeOrigin, movement.GroundProbeRadius);
        Gizmos.DrawWireSphere(probeEnd, movement.GroundProbeRadius);
        Gizmos.DrawLine(probeOrigin, probeEnd);

        Vector3 samplePoint = movement.GroundProbePosition;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(samplePoint, terrainRoadProbeRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(movement.GroundContactPoint, 0.04f);
    }

    private bool TryGetSwitchId(Collider surfaceCollider, Vector3 contactPoint, out uint switchId)
    {
        if (TryGetExplicitSurfaceSwitch(contactPoint, out switchId))
            return true;

        FootstepSurface directSurface = surfaceCollider.GetComponent<FootstepSurface>();
        if (directSurface != null)
        {
            switchId = GetSwitchId(directSurface.SurfaceType);
            return true;
        }

        if (waterLayer >= 0 && surfaceCollider.gameObject.layer == waterLayer)
        {
            switchId = WaterSwitchId;
            return true;
        }

        if (surfaceCollider is TerrainCollider terrainCollider)
            return TryGetTerrainSwitchId(terrainCollider, contactPoint, out switchId);

        // Non-terrain ground uses its layer name as a simple surface convention.
        string layerName = LayerMask.LayerToName(surfaceCollider.gameObject.layer);
        return TryMapSurfaceName(layerName, out switchId);
    }

    private bool TryGetExplicitSurfaceSwitch(Vector3 contactPoint, out uint switchId)
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
            contactPoint + Vector3.up * 0.05f,
            explicitSurfaceProbeRadius,
            explicitSurfaceHits,
            ~0,
            QueryTriggerInteraction.Collide);

        FootstepSurface closestSurface = null;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = explicitSurfaceHits[i];
            if (hit == null || hit.transform.IsChildOf(transform))
                continue;

            FootstepSurface candidate = hit.GetComponent<FootstepSurface>();
            if (candidate == null)
                candidate = hit.GetComponentInParent<FootstepSurface>();
            if (candidate == null)
                continue;

            float distance = (hit.ClosestPoint(contactPoint) - contactPoint).sqrMagnitude;
            if (distance >= closestDistance)
                continue;

            closestDistance = distance;
            closestSurface = candidate;
        }

        if (closestSurface == null)
        {
            switchId = DirtSwitchId;
            return false;
        }

        switchId = GetSwitchId(closestSurface.SurfaceType);
        return true;
    }

    private uint GetSwitchId(FootstepSurfaceType surfaceType)
    {
        return surfaceType switch
        {
            FootstepSurfaceType.Grass => GrassSwitchId,
            FootstepSurfaceType.Gravel => GravelSwitchId,
            FootstepSurfaceType.Rock => RockSwitchId,
            FootstepSurfaceType.Water => WaterSwitchId,
            _ => DirtSwitchId
        };
    }

    private bool TryGetTerrainSwitchId(TerrainCollider terrainCollider, Vector3 contactPoint, out uint switchId)
    {
        TerrainData terrainData = terrainCollider.terrainData;
        if (terrainData == null || terrainData.terrainLayers == null || terrainData.terrainLayers.Length == 0)
        {
            switchId = DirtSwitchId;
            return true;
        }

        Vector3 localPoint = contactPoint - terrainCollider.transform.position;
        float normalizedX = Mathf.Clamp01(localPoint.x / terrainData.size.x);
        float normalizedZ = Mathf.Clamp01(localPoint.z / terrainData.size.z);
        int centerX = Mathf.Clamp(Mathf.RoundToInt(normalizedX * (terrainData.alphamapWidth - 1)), 0, terrainData.alphamapWidth - 1);
        int centerY = Mathf.Clamp(Mathf.RoundToInt(normalizedZ * (terrainData.alphamapHeight - 1)), 0, terrainData.alphamapHeight - 1);

        int radiusX = Mathf.CeilToInt(terrainRoadProbeRadius / terrainData.size.x * terrainData.alphamapWidth);
        int radiusY = Mathf.CeilToInt(terrainRoadProbeRadius / terrainData.size.z * terrainData.alphamapHeight);
        int startX = Mathf.Max(0, centerX - radiusX);
        int startY = Mathf.Max(0, centerY - radiusY);
        int sampleWidth = Mathf.Min(terrainData.alphamapWidth - startX, radiusX * 2 + 1);
        int sampleHeight = Mathf.Min(terrainData.alphamapHeight - startY, radiusY * 2 + 1);
        float[,,] weights = terrainData.GetAlphamaps(startX, startY, sampleWidth, sampleHeight);

        // Detect painted Road anywhere near the foot contact, even when the
        // ground probe point falls slightly outside the visible path center.
        for (int i = 0; i < terrainData.terrainLayers.Length; i++)
        {
            TerrainLayer layer = terrainData.terrainLayers[i];
            if (layer == null || !IsRoadLayer(layer.name))
                continue;

            for (int y = 0; y < sampleHeight; y++)
            {
                for (int x = 0; x < sampleWidth; x++)
                {
                    if (weights[y, x, i] > 0f)
                    {
                        switchId = GravelSwitchId;
                        return true;
                    }
                }
            }
        }

        int centerSampleX = centerX - startX;
        int centerSampleY = centerY - startY;
        int dominantLayer = 0;
        for (int i = 1; i < terrainData.terrainLayers.Length; i++)
        {
            if (weights[centerSampleY, centerSampleX, i] > weights[centerSampleY, centerSampleX, dominantLayer])
                dominantLayer = i;
        }

        string terrainLayerName = terrainData.terrainLayers[dominantLayer].name;
        return TryMapSurfaceName(terrainLayerName, out switchId);
    }

    private bool IsRoadLayer(string layerName)
    {
        return !string.IsNullOrEmpty(layerName) &&
               (layerName.ToLowerInvariant().Contains("road") ||
                layerName.ToLowerInvariant().Contains("gravel"));
    }

    private bool TryMapSurfaceName(string surfaceName, out uint switchId)
    {
        if (string.IsNullOrEmpty(surfaceName))
        {
            switchId = DirtSwitchId;
            return true;
        }

        string normalizedName = surfaceName.ToLowerInvariant();
        if (normalizedName.Contains("grass"))
            switchId = GrassSwitchId;
        else if (normalizedName.Contains("rock"))
            switchId = RockSwitchId;
        else if (normalizedName.Contains("road") || normalizedName.Contains("gravel"))
            switchId = GravelSwitchId;
        else if (normalizedName.Contains("water"))
            switchId = WaterSwitchId;
        else if (normalizedName.Contains("ground") || normalizedName.Contains("dirt"))
            switchId = DirtSwitchId;
        else
            switchId = DirtSwitchId;

        return true;
    }
}
