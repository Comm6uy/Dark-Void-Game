using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class ShopItemUI : MonoBehaviour, ISelectHandler
{
    [Serializable]
    private struct RowLayout
    {
        public Vector2 iconPosition;
        public float iconSize, textLeft, rightInset;
        public float titleTop, titleHeight, titleSize;
        public float stateTop, stateHeight, stateSize, coinSize, coinGap;
    }

    [Header("Готовые элементы префаба")]
    [SerializeField] private RawImage icon, coin;
    [SerializeField] private TMP_Text title, status;
    [SerializeField] private GameObject selection;
    [SerializeField] private Button button;
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color mutedTint = new Color(0.48f, 0.48f, 0.48f);
    [Header("Две раскладки строки (высота задаётся LayoutElement)")]
    [SerializeField] private RowLayout expanded, compact;
    [Header("Просмотр каталога в редакторе; не инвентарь")]
    [SerializeField] private ShopCatalog previewCatalog;
    [SerializeField] private string previewProductId;
    [SerializeField] private bool previewCompact;

    private ShopProduct product;
    private Action<ShopProduct> clicked;
    private Action<ShopItemUI> focused;
    private bool showPrice, isCompact;
    private bool editorDirty = true, lastPreviewCompact;
    private string lastTitle, lastId;
    private int lastPrice;
    private Texture lastIcon, lastCoin;
    public RectTransform Rect => (RectTransform)transform;
    public string PreviewProductId => previewProductId;

    public bool IsConfigured => icon != null && coin != null && title != null &&
        status != null && selection != null && button != null;

    public void Bind(ShopProduct item, ShopCatalog catalog, Action<ShopProduct> onClick,
        Action<ShopItemUI> onFocus)
    {
        product = item;
        clicked = onClick;
        focused = onFocus;
        icon.texture = item.Icon;
        coin.texture = catalog.CoinIcon;
        title.text = item.Title;
        button.onClick.RemoveListener(Click);
        button.onClick.AddListener(Click);
    }

    private void Update()
    {
        if (Application.IsPlaying(gameObject) || !IsConfigured || previewCatalog == null) return;
        ShopProduct sample = previewCatalog.Find(previewProductId);
        if (sample == null) return;
        if (!editorDirty && lastId == sample.Id && lastTitle == sample.Title && lastPrice == sample.Price &&
            lastIcon == sample.Icon && lastCoin == previewCatalog.CoinIcon && lastPreviewCompact == previewCompact) return;
        editorDirty = false;
        lastId = sample.Id;
        lastTitle = sample.Title;
        lastPrice = sample.Price;
        lastIcon = sample.Icon;
        lastCoin = previewCatalog.CoinIcon;
        lastPreviewCompact = previewCompact;
        // Только отображение данных; никаких чтений/записей YG2 в edit mode.
        product = sample;
        icon.texture = sample.Icon;
        coin.texture = previewCatalog.CoinIcon;
        title.text = sample.Title;
        isCompact = previewCompact;
        bool starter = sample.Id == previewCatalog.StarterFlashlightId;
        Refresh(starter ? ShopItemState.Equipped : ShopItemState.NotOwnedAffordable, false);
    }

    private void OnEnable() => editorDirty = true;
    private void OnValidate() => editorDirty = true;

    public void SetCompact(bool value)
    {
        isCompact = value;
        if (!Application.IsPlaying(gameObject)) previewCompact = value;
        RowLayout layout = value ? compact : expanded;
        Place(icon.rectTransform, layout.iconPosition.x, layout.iconPosition.y,
            layout.iconSize, layout.iconSize);
        TextRect(title.rectTransform, layout.textLeft, layout.titleTop, layout.rightInset, layout.titleHeight);
        title.fontSizeMax = layout.titleSize;
        title.fontSizeMin = layout.titleSize * 0.8f;
        title.fontSize = layout.titleSize;
        Place(coin.rectTransform, layout.textLeft, layout.stateTop + 4f, layout.coinSize, layout.coinSize);
        TextRect(status.rectTransform, layout.textLeft + (showPrice ? layout.coinSize + layout.coinGap : 0f),
            layout.stateTop, layout.rightInset, layout.stateHeight);
        status.fontSizeMax = layout.stateSize;
        status.fontSizeMin = layout.stateSize * 0.8f;
        status.fontSize = layout.stateSize;
    }

    public void Refresh(ShopItemState state, bool selected)
    {
        showPrice = state != ShopItemState.Owned && state != ShopItemState.Equipped;
        Color tint = state == ShopItemState.Equipped ? mutedTint : normalTint;
        icon.color = title.color = tint;
        status.color = state == ShopItemState.NotOwnedUnaffordable ? mutedTint : tint;
        coin.color = status.color;
        coin.gameObject.SetActive(showPrice);
        status.text = state == ShopItemState.Equipped ? "Экипирован" :
            state == ShopItemState.Owned ? "Приобретён" : product.Price + " M";
        selection.SetActive(selected);
        SetCompact(isCompact);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void TextRect(RectTransform rect, float left, float top, float right, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private void Click() => clicked?.Invoke(product);
    public void OnSelect(BaseEventData eventData) => focused?.Invoke(this);
    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Click);
    }
}
