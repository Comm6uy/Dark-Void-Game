using System;
using UnityEngine;

/// <summary>Управляет только двумя панелями и Safe Area; остальные RectTransform редактируются напрямую.</summary>
[ExecuteAlways]
public sealed class ShopLayoutUI : MonoBehaviour
{
    [Serializable]
    private struct PanelRect
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax;
        public void Apply(RectTransform target)
        {
            target.anchorMin = anchorMin;
            target.anchorMax = anchorMax;
            target.offsetMin = offsetMin;
            target.offsetMax = offsetMax;
        }
    }

    [SerializeField] private RectTransform root, listPanel, detailsPanel;
    [Header("Размер дизайн-области и безопасные поля")]
    [SerializeField, Min(100f)] private float designHeight = 1000f;
    [SerializeField] private Vector2 designWidthRange = new Vector2(1500f, 2100f);
    [SerializeField] private Vector2 safePadding = Vector2.zero;
    [Header("Полный список")]
    [SerializeField] private PanelRect fullList;
    [Header("Список рядом с карточкой")]
    [SerializeField] private PanelRect narrowList, detailCard;
    [Header("Предпросмотр без Play Mode")]
    [SerializeField] private bool showDetailsInEditor;

    private bool detailed, dirty = true;
    private Vector2 previousSize;
    private Rect previousSafeArea;
    public bool IsConfigured => root != null && listPanel != null && detailsPanel != null;

    public void SetDetailed(bool value)
    {
        detailed = value;
        dirty = true;
        ApplyLayout();
    }

    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;
    private void Update() => ApplyLayout();

    [ContextMenu("Обновить раскладку")]
    public void ApplyLayout()
    {
        if (!IsConfigured) return;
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
        bool show = playing ? detailed : showDetailsInEditor;
        (show ? narrowList : fullList).Apply(listPanel);
        detailCard.Apply(detailsPanel);
        if (detailsPanel.gameObject.activeSelf != show) detailsPanel.gameObject.SetActive(show);
        foreach (ShopItemUI row in listPanel.GetComponentsInChildren<ShopItemUI>(true))
            if (row.IsConfigured) row.SetCompact(show);
    }
}
