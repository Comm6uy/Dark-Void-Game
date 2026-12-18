using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Общая часть белая; улучшение — чёрные восходящие штрихи на белом,
/// потеря — белые нисходящие штрихи на чёрном. Разница ограничена значениями обоих предметов.
/// Одна UI-сетка без материалов, текстур шума и обновления каждый кадр.
/// </summary>
public sealed class ShopComparisonGraphic : MaskableGraphic
{
    [SerializeField, Range(1, 5)] private int baseline = 2, candidate = 2;
    [SerializeField, Min(0.5f)] private float borderThickness = 3f;
    [SerializeField, Min(2f)] private float stripeSpacing = 7f;
    [SerializeField, Min(0.5f)] private float stripeThickness = 2.4f;
    [SerializeField, Range(-1f, 1f)] private float stripeSlant = -0.32f;

    public void SetValues(int equipped, int selected)
    {
        baseline = Mathf.Clamp(equipped, 1, 5);
        candidate = Mathf.Clamp(selected, 1, 5);
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width < 8f || r.height < 8f) return;
        // Белая рамка и чёрная внутренняя область.
        Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, Color.white);
        float border = Mathf.Clamp(borderThickness, 0.5f, Mathf.Min(r.width, r.height) / 3f);
        r = new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f);
        Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, Color.black);
        float low = r.xMin + r.width * Mathf.Min(baseline, candidate) / 5f;
        float high = r.xMin + r.width * Mathf.Max(baseline, candidate) / 5f;
        Quad(vh, r.xMin, r.yMin, low, r.yMax, Color.white);
        if (baseline == candidate) return;
        bool improved = candidate > baseline;
        Quad(vh, low, r.yMin, high, r.yMax, improved ? Color.white : Color.black);
        Color stripeColor = improved ? Color.black : Color.white;
        // Меняется только знак наклона: улучшение /, ухудшение \.
        float spacing = Mathf.Max(2f, stripeSpacing);
        float thickness = Mathf.Clamp(stripeThickness, 0.5f, spacing - 0.5f);
        float slant = r.height * Mathf.Abs(stripeSlant) * (improved ? 1f : -1f);
        for (float x = low - Mathf.Max(0f, slant); x < high + Mathf.Max(0f, -slant); x += spacing)
        {
            // Делим наклонный штрих на короткие горизонтальные трапеции.
            const int slices = 8;
            for (int i = 0; i < slices; i++)
            {
                float t0 = (float)i / slices, t1 = (float)(i + 1) / slices;
                float a = Mathf.Clamp(x + slant * t0, low, high);
                float b = Mathf.Clamp(x + slant * t0 + thickness, low, high);
                float c = Mathf.Clamp(x + slant * t1 + thickness, low, high);
                float d = Mathf.Clamp(x + slant * t1, low, high);
                int start = vh.currentVertCount;
                Vertex(vh, a, Mathf.Lerp(r.yMin, r.yMax, t0), stripeColor);
                Vertex(vh, b, Mathf.Lerp(r.yMin, r.yMax, t0), stripeColor);
                Vertex(vh, c, Mathf.Lerp(r.yMin, r.yMax, t1), stripeColor);
                Vertex(vh, d, Mathf.Lerp(r.yMin, r.yMax, t1), stripeColor);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }

    private void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color tint)
    {
        int start = vh.currentVertCount;
        Vertex(vh, x0, y0, tint);
        Vertex(vh, x0, y1, tint);
        Vertex(vh, x1, y1, tint);
        Vertex(vh, x1, y0, tint);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }

    private void Vertex(VertexHelper vh, float x, float y, Color tint)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = new Vector3(x, y, 0f);
        vertex.color = tint * color;
        vertex.uv0 = Vector2.zero;
        vh.AddVert(vertex);
    }
}
