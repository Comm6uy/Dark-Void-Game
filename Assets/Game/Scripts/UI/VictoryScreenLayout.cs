using UnityEngine;

/// <summary>Пропорции окна относительно макета 1280×832, с учётом Safe Area.</summary>
[ExecuteAlways]
public sealed class VictoryScreenLayout : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private Vector2 referenceViewport = new Vector2(1280f, 832f);
    [SerializeField] private Vector2 safePadding = Vector2.zero;

    private RectTransform viewport;
    private Vector2 previousSize;
    private Rect previousSafeArea;
    private bool dirty = true;

    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;
    private void Update() => ApplyLayout();

    public void ApplyLayout()
    {
        if (panel == null) return;
        if (viewport == null) viewport = transform as RectTransform;
        if (viewport == null) return;
        Vector2 size = viewport.rect.size;
        bool playing = Application.IsPlaying(gameObject);
        Rect safe = playing ? Screen.safeArea : new Rect(0f, 0f, 1f, 1f);
        if (!dirty && size == previousSize && safe == previousSafeArea) return;
        if (size.x <= 0f || size.y <= 0f) return;

        Vector2 available = size;
        Vector2 offset = Vector2.zero;
        if (playing && Screen.width > 0 && Screen.height > 0)
        {
            available = new Vector2(size.x * safe.width / Screen.width,
                size.y * safe.height / Screen.height);
            offset = new Vector2((safe.center.x / Screen.width - 0.5f) * size.x,
                (safe.center.y / Screen.height - 0.5f) * size.y);
        }

        available -= safePadding * 2f;
        if (available.x <= 0f || available.y <= 0f) return;
        float width = Mathf.Max(panel.rect.width, referenceViewport.x);
        float height = Mathf.Max(panel.rect.height, referenceViewport.y);
        float scale = Mathf.Min(available.x / Mathf.Max(1f, width),
            available.y / Mathf.Max(1f, height));
        panel.localScale = new Vector3(scale, scale, 1f);
        panel.anchoredPosition = offset;
        previousSize = size;
        previousSafeArea = safe;
        dirty = false;
    }
}
