using UnityEngine;

/// <summary>Масштабирует магазин в Safe Area. Открытие карточки меняет только её видимость.</summary>
[ExecuteAlways]
public sealed class ShopLayoutUI : MonoBehaviour
{
    [SerializeField] private RectTransform root, detailsPanel;
    [Header("Размер дизайн-области и безопасные поля")]
    [SerializeField, Min(100f)] private float designHeight = 1000f;
    [SerializeField] private Vector2 designWidthRange = new Vector2(1500f, 2100f);
    [SerializeField] private Vector2 safePadding = Vector2.zero;
    [Header("Предпросмотр без Play Mode")]
    [SerializeField] private bool showDetailsInEditor;

    private bool detailed, dirty = true;
    private Vector2 previousSize;
    private Rect previousSafeArea;
    public bool IsConfigured => root != null && detailsPanel != null;

    public void SetDetailed(bool value)
    {
        detailed = value;
        ApplyDetailVisibility();
    }

    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;
    private void Update() => ApplyLayout();

    [ContextMenu("Обновить раскладку")]
    public void ApplyLayout()
    {
        if (!IsConfigured) return;
        ApplyDetailVisibility();
        RectTransform parent = root.parent as RectTransform;
        if (parent == null) return;
        Vector2 size = parent.rect.size;
        bool playing = Application.IsPlaying(gameObject);
        Rect safe = playing ? Screen.safeArea : new Rect(0f, 0f, 1f, 1f);
        if (!dirty && size == previousSize && safe == previousSafeArea) return;
        if (size.x <= 0f || size.y <= 0f) return;
        Vector2 available = size;
        Vector2 offset = Vector2.zero;
        if (playing && Screen.width > 0 && Screen.height > 0)
        {
            available = new Vector2(size.x * safe.width / Screen.width, size.y * safe.height / Screen.height);
            offset = new Vector2((safe.center.x / Screen.width - 0.5f) * size.x,
                (safe.center.y / Screen.height - 0.5f) * size.y);
        }
        available -= safePadding * 2f;
        if (available.x <= 0f || available.y <= 0f) return;
        previousSize = size;
        previousSafeArea = safe;
        dirty = false;
        float height = Mathf.Max(100f, designHeight);
        float min = Mathf.Max(100f, designWidthRange.x);
        float max = Mathf.Max(min, designWidthRange.y);
        float width = Mathf.Clamp(available.x / available.y * height, min, max);
        float scale = Mathf.Min(available.x / width, available.y / height);
        root.sizeDelta = new Vector2(width, height);
        root.localScale = new Vector3(scale, scale, 1f);
        root.anchoredPosition = offset;
    }

    private void ApplyDetailVisibility()
    {
        if (detailsPanel == null) return;
        bool show = Application.IsPlaying(gameObject) ? detailed : showDetailsInEditor;
        if (detailsPanel.gameObject.activeSelf != show) detailsPanel.gameObject.SetActive(show);
    }
}
