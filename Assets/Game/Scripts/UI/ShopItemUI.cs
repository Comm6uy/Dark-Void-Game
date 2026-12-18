using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class ShopItemUI : MonoBehaviour, ISelectHandler
{
    [Header("Готовые элементы префаба")]
    [SerializeField] private RawImage icon, coin;
    [SerializeField] private TMP_Text title, status;
    [SerializeField] private GameObject selection;
    [SerializeField] private Button button;
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color mutedTint = new Color(0.48f, 0.48f, 0.48f);
    [Header("Подпись цены/владения; расположение задаётся в префабе")]
    [SerializeField, Min(1f)] private float priceFontSize = 52f;
    [SerializeField, Min(1f)] private float ownedFontSize = 36f;
    [Header("Просмотр каталога в редакторе; не инвентарь")]
    [SerializeField] private ShopCatalog previewCatalog;
    [SerializeField] private string previewProductId;

    private ShopProduct product;
    private Action<ShopProduct> clicked;
    private Action<ShopItemUI, BaseEventData> focused;
    private bool editorDirty = true;
    private string lastTitle, lastId;
    private int lastPrice;
    private Texture lastIcon, lastCoin;
    public RectTransform Rect => (RectTransform)transform;
    public string PreviewProductId => previewProductId;

    public bool IsConfigured => icon != null && coin != null && title != null &&
        status != null && selection != null && button != null;

    public void Bind(ShopProduct item, ShopCatalog catalog, Action<ShopProduct> onClick,
        Action<ShopItemUI, BaseEventData> onFocus)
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
            lastIcon == sample.Icon && lastCoin == previewCatalog.CoinIcon) return;
        editorDirty = false;
        lastId = sample.Id;
        lastTitle = sample.Title;
        lastPrice = sample.Price;
        lastIcon = sample.Icon;
        lastCoin = previewCatalog.CoinIcon;
        // Только отображение данных; никаких чтений/записей YG2 в edit mode.
        product = sample;
        icon.texture = sample.Icon;
        coin.texture = previewCatalog.CoinIcon;
        title.text = sample.Title;
        bool starter = sample.Id == previewCatalog.StarterFlashlightId;
        Refresh(starter ? ShopItemState.Equipped : ShopItemState.NotOwnedAffordable, false);
    }

    private void OnEnable() => editorDirty = true;
    private void OnValidate() => editorDirty = true;

    public void Refresh(ShopItemState state, bool selected)
    {
        bool showPrice = state != ShopItemState.Owned && state != ShopItemState.Equipped;
        Color tint = state == ShopItemState.Equipped ? mutedTint : normalTint;
        icon.color = title.color = tint;
        // Недостаток монет показывается только в карточке, не меняет вид строки.
        status.color = tint;
        coin.color = normalTint;
        coin.gameObject.SetActive(showPrice);
        status.text = state == ShopItemState.Equipped ? "Экипирован" :
            showPrice ? product.Price + " M" : "";
        float size = showPrice ? priceFontSize : ownedFontSize;
        if (status.fontSize != size) status.fontSize = size;
        selection.SetActive(selected);
    }

    private void Click() => clicked?.Invoke(product);
    public void OnSelect(BaseEventData eventData) => focused?.Invoke(this, eventData);
    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Click);
    }
}
