using UnityEngine;
using UnityEngine.UI;

/// <summary>Редактируемая рамка UI; рисуется и в сцене, и в Prefab Mode.</summary>
public sealed class ShopOutlineGraphic : MaskableGraphic
{
    [SerializeField, Min(0.5f)] private float thickness = 3f;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float t = Mathf.Min(Mathf.Max(0.5f, thickness), Mathf.Min(r.width, r.height) / 2f);
        Quad(vh, r.xMin, r.yMin, r.xMax, r.yMin + t);
        Quad(vh, r.xMin, r.yMax - t, r.xMax, r.yMax);
        Quad(vh, r.xMin, r.yMin + t, r.xMin + t, r.yMax - t);
        Quad(vh, r.xMax - t, r.yMin + t, r.xMax, r.yMax - t);
    }
    private void Quad(VertexHelper vh, float x0, float y0, float x1, float y1)
    {
        int start = vh.currentVertCount;
        vh.AddVert(new Vector3(x0, y0, 0f), color, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1, 0f), color, Vector2.zero);
        vh.AddVert(new Vector3(x1, y1, 0f), color, Vector2.zero);
        vh.AddVert(new Vector3(x1, y0, 0f), color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
