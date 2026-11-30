using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LowHealthVignetteGraphic : MaskableGraphic
{
    [Tooltip("At 0 the clear center is already large. Increase to shrink the visible border; at 1 the vignette is hidden.")]
    [Range(0f, 1f)]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("edgeWidth")]
    private float centerClearRadius = 0f;
    [Range(8, 64)] [SerializeField] private int horizontalSegments = 32;
    [Range(6, 36)] [SerializeField] private int verticalSegments = 18;

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();

        Rect rect = GetPixelAdjustedRect();
        int columns = Mathf.Max(8, horizontalSegments);
        int rows = Mathf.Max(6, verticalSegments);
        float halfWidth = rect.width * 0.5f;
        float halfHeight = rect.height * 0.5f;
        float radiusUnit = Mathf.Max(0.001f, Mathf.Min(halfWidth, halfHeight));
        float normalizedHalfWidth = halfWidth / radiusUnit;
        float normalizedHalfHeight = halfHeight / radiusUnit;
        float outerRadius = Mathf.Sqrt(
            normalizedHalfWidth * normalizedHalfWidth + normalizedHalfHeight * normalizedHalfHeight);
        float minimumClearRadius = outerRadius * 0.72f;
        float clearRadius = Mathf.Lerp(minimumClearRadius, outerRadius, Mathf.Clamp01(centerClearRadius));

        for (int y = 0; y <= rows; y++)
        {
            float v = y / (float)rows;
            float normalizedY = (v * 2f - 1f) * normalizedHalfHeight;

            for (int x = 0; x <= columns; x++)
            {
                float u = x / (float)columns;
                float normalizedX = (u * 2f - 1f) * normalizedHalfWidth;
                float radialDistance = Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY);
                float fade = Mathf.InverseLerp(clearRadius, outerRadius, radialDistance);
                float edgeAlpha = fade * fade * (3f - 2f * fade);

                Color vertexColor = color;
                vertexColor.a *= edgeAlpha;
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = new Vector3(
                    Mathf.Lerp(rect.xMin, rect.xMax, u),
                    Mathf.Lerp(rect.yMin, rect.yMax, v));
                vertex.color = vertexColor;
                vertexHelper.AddVert(vertex);
            }
        }

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int bottomLeft = y * (columns + 1) + x;
                int topLeft = bottomLeft + columns + 1;
                vertexHelper.AddTriangle(bottomLeft, bottomLeft + 1, topLeft + 1);
                vertexHelper.AddTriangle(bottomLeft, topLeft + 1, topLeft);
            }
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        centerClearRadius = Mathf.Clamp01(centerClearRadius);
        horizontalSegments = Mathf.Clamp(horizontalSegments, 8, 64);
        verticalSegments = Mathf.Clamp(verticalSegments, 6, 36);
        SetVerticesDirty();
    }
#endif
}
