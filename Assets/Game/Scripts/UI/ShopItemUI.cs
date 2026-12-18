using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class ShopItemUI : MonoBehaviour, ISelectHandler
{
    [Serializable]
    private struct CharacterRowLayout
    {
        public Vector2 portraitBounds, portraitCenter;
        public float textLeft, rightInset, titleTop, titleHeight, stateTop, stateHeight;
    }

    [Header("Готовые элементы префаба")]
    [SerializeField] private RawImage icon, coin;
    [SerializeField] private Image portraitBackground;
    [SerializeField] private Vector2 iconBounds = new Vector2(88f, 88f);
    [SerializeField] private TMP_Text title, status;
    [SerializeField] private GameObject selection;
    [SerializeField] private Button button;
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color mutedTint = new Color(0.48f, 0.48f, 0.48f);
    [Header("Подпись цены/владения; расположение задаётся в префабе")]
    [SerializeField, Min(1f)] private float priceFontSize = 52f;
    [SerializeField, Min(1f)] private float ownedFontSize = 36f;
    [Header("Только персонажи — отступы в единицах UI от левого верхнего угла")]
    [SerializeField] private CharacterRowLayout characterLayout = new CharacterRowLayout
    {
        portraitBounds = new Vector2(104f, 104f),
        portraitCenter = new Vector2(76f, -72f),
        textLeft = 136f, rightInset = 12f,
        titleTop = 8f, titleHeight = 56f,
        stateTop = 60f, stateHeight = 72f
    };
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
    private Rect lastIconUV;
    public RectTransform Rect => (RectTransform)transform;
    public string PreviewProductId => previewProductId;

    public bool IsConfigured => icon != null && coin != null && title != null &&
        status != null && selection != null && button != null && portraitBackground != null;

    public void Bind(ShopProduct item, ShopCatalog catalog, Action<ShopProduct> onClick,
        Action<ShopItemUI, BaseEventData> onFocus)
    {
        product = item;
        clicked = onClick;
        focused = onFocus;
        ApplyIcon(item);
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
            lastIcon == sample.Icon && lastCoin == previewCatalog.CoinIcon && lastIconUV == sample.IconUV) return;
        editorDirty = false;
        lastId = sample.Id;
        lastTitle = sample.Title;
        lastPrice = sample.Price;
        lastIcon = sample.Icon;
        lastCoin = previewCatalog.CoinIcon;
        lastIconUV = sample.IconUV;
        // Только отображение данных; никаких чтений/записей YG2 в edit mode.
        product = sample;
        ApplyIcon(sample);
        coin.texture = previewCatalog.CoinIcon;
        title.text = sample.Title;
        bool starter = sample.Id == previewCatalog.GetStarterId(sample.Category);
        Refresh(starter ? ShopItemState.Equipped : ShopItemState.NotOwnedAffordable, false);
    }

    private void OnEnable() => editorDirty = true;
    private void OnValidate() => editorDirty = true;

    private void ApplyCharacterLayout()
    {
        icon.rectTransform.anchoredPosition = characterLayout.portraitCenter;
        portraitBackground.rectTransform.anchoredPosition = characterLayout.portraitCenter;
        portraitBackground.rectTransform.sizeDelta = characterLayout.portraitBounds;
        title.rectTransform.anchoredPosition = new Vector2(characterLayout.textLeft, -characterLayout.titleTop);
        title.rectTransform.sizeDelta = new Vector2(-characterLayout.textLeft - characterLayout.rightInset,
            characterLayout.titleHeight);
        // Coin и State по-прежнему размещает существующий HorizontalLayoutGroup.
        // Поднимается вся группа, одинаково для цены и подписи «Экипирован».
        RectTransform stateRow = (RectTransform)status.rectTransform.parent;
        stateRow.anchoredPosition = new Vector2(characterLayout.textLeft, -characterLayout.stateTop);
        stateRow.sizeDelta = new Vector2(-characterLayout.textLeft - characterLayout.rightInset,
            characterLayout.stateHeight);
    }

    private void ApplyIcon(ShopProduct item)
    {
        icon.texture = item.Icon;
        icon.uvRect = item.IconUV;
        bool character = item.Category == ShopCategory.Characters;
        portraitBackground.gameObject.SetActive(character);
        if (character) ApplyCharacterLayout();
        Vector2 bounds = character ? characterLayout.portraitBounds : iconBounds;
        Vector2 size = bounds;
        if (character && item.Icon != null)
        {
            float width = item.Icon.width * item.IconUV.width;
            float height = item.Icon.height * item.IconUV.height;
            float scale = Mathf.Min(bounds.x / width, bounds.y / height);
            size = new Vector2(width * scale, height * scale);
        }
        icon.rectTransform.sizeDelta = size;
    }

    public void Refresh(ShopItemState state, bool selected)
    {
        bool showPrice = state != ShopItemState.Owned && state != ShopItemState.Equipped;
        Color tint = state == ShopItemState.Equipped ? mutedTint : normalTint;
        icon.color = title.color = tint;
        portraitBackground.color = new Color(0.75f * tint.r, 0.75f * tint.g, 0.75f * tint.b, 1f);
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
