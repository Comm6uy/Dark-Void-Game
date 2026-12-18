using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YG;

/// <summary>Заполняет готовую структуру магазина. Создаёт только недостающие строки каталога.</summary>
[DisallowMultipleComponent]
[ExecuteAlways]
public sealed class ShopPanelUI : MonoBehaviour
{
    [SerializeField] private ShopCatalog catalog;
    [SerializeField] private ShopItemUI listItemPrefab;
    [SerializeField] private MenuScript menu;
    [Header("Постоянные элементы сцены")]
    [SerializeField] private ShopLayoutUI layout;
    [SerializeField] private ShopDetailsUI details;
    [SerializeField] private RectTransform content;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private CanvasGroup inputGroup;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private Button close;
    [SerializeField] private Button flashlightsTab, charactersTab;
    [SerializeField] private RawImage balanceCoin;
    [SerializeField] private Image frontPreview, sidePreview;
    [Header("Позиции видов внутри превью (0..1)")]
    [SerializeField] private Vector2 frontPosition = new Vector2(0.28f, 0.5f);
    [SerializeField] private Vector2 sidePosition = new Vector2(0.72f, 0.5f);
    [SerializeField] private Vector2 singlePosition = new Vector2(0.5f, 0.5f);
    [Header("Образец карточки и превью в редакторе (не экипировка)")]
    [SerializeField] private string editorProductId = "flashlight.classic";
    [SerializeField] private ShopCategory editorCategory = ShopCategory.Flashlights;
#if UNITY_EDITOR
    [Header("Временный тест интерфейса — только Unity Editor")]
    [Tooltip("Покупки, баланс и экипировка только в памяти текущего Play-сеанса. Не меняет Wallet и сохранения.")]
    [SerializeField] private bool editorTestMode;
    [SerializeField, Min(0)] private int editorTestStartingBalance = 3000;
    private readonly HashSet<string> testOwnedIds = new HashSet<string>();
    private bool testInitialized;
    private int testBalance;
    private readonly Dictionary<ShopCategory, string> testEquippedIds = new Dictionary<ShopCategory, string>();
#endif
    private bool editorDirty = true;
    private readonly List<ShopItemUI> rows = new List<ShopItemUI>();
    private readonly List<ShopProduct> products = new List<ShopProduct>();
    private readonly Dictionary<ShopCategory, float> categoryScroll = new Dictionary<ShopCategory, float>();
    private ShopCategory activeCategory = ShopCategory.Flashlights;
    private ShopProduct selected, equipped;
    private bool ready, detailOpen, initialized, subscribed;
    private float previewClock;
    private int previousFrame = -1;
    private bool CanInteract => Application.IsPlaying(gameObject) && ready &&
        isActiveAndEnabled && !YG2.isPauseGame && !YG2.nowAdsShow;

    private bool IsEditorTestMode
    {
        get
        {
#if UNITY_EDITOR
            return Application.IsPlaying(gameObject) && editorTestMode;
#else
            return false;
#endif
        }
    }

    private int CurrentBalance
    {
        get
        {
#if UNITY_EDITOR
            if (IsEditorTestMode)
            {
                EnsureTestSession();
                return testBalance;
            }
#endif
            return Wallet.Balance;
        }
    }

    private ShopProduct ResolveEquipped(ShopCategory category)
    {
#if UNITY_EDITOR
        if (IsEditorTestMode)
        {
            EnsureTestSession();
            return catalog.Find(testEquippedIds[category]);
        }
#endif
        return catalog.Find(catalog.GetStarterId(category));
    }

#if UNITY_EDITOR
    private void EnsureTestSession()
    {
        if (testInitialized) return;
        testBalance = Mathf.Max(0, editorTestStartingBalance);
        testOwnedIds.Clear();
        testOwnedIds.Add(catalog.StarterFlashlightId);
        testOwnedIds.Add(catalog.StarterCharacterId);
        testEquippedIds.Clear();
        testEquippedIds[ShopCategory.Flashlights] = catalog.StarterFlashlightId;
        testEquippedIds[ShopCategory.Characters] = catalog.StarterCharacterId;
        testInitialized = true;
    }

    [ContextMenu("Сбросить тестовые покупки и баланс")]
    private void ResetTestPurchases()
    {
        testInitialized = false;
        testOwnedIds.Clear();
        testEquippedIds.Clear();
        if (Application.IsPlaying(gameObject) && ready)
        {
            equipped = ResolveEquipped(activeCategory);
            Refresh();
        }
        else editorDirty = true;
    }

    // В том числе при отключённой перезагрузке домена: не переносим тест между Play-сеансами.
    private void OnApplicationQuit()
    {
        testInitialized = false;
        testOwnedIds.Clear();
        testEquippedIds.Clear();
    }

    private void ApplyTestAction()
    {
        if (!IsEditorTestMode || !CanInteract || !detailOpen || selected == null ||
            selected.Category != activeCategory) return;
        ShopItemState state = GetState(selected);
        if (state == ShopItemState.NotOwnedAffordable)
        {
            if (!IsPurchaseAllowed(selected)) return;
            // Повторная покупка не проходит эту ветку. Покупка не экипирует предмет.
            if (testOwnedIds.Contains(selected.Id) || testBalance < selected.Price) return;
            testBalance -= selected.Price;
            testOwnedIds.Add(selected.Id);
        }
        else if (state == ShopItemState.Owned)
        {
            if (!IsEquipAllowed(selected)) return;
            testEquippedIds[selected.Category] = selected.Id;
            equipped = selected; // Только база сравнения UI, без обращения к игроку.
        }
        else return;
        Refresh();
    }
#endif

    private void OnEnable()
    {
        if (!Application.IsPlaying(gameObject)) { editorDirty = true; return; }
        Wallet.Changed += Refresh;
        YG2.onGetSDKData += Refresh;
        subscribed = true;
        if (close != null) close.onClick.AddListener(Close);
        ready = ValidateReferences();
        if (!ready) return; // Статическая структура всё равно видна и доступна в Hierarchy.
        details.BackButton.onClick.AddListener(BackToList);
        flashlightsTab.onClick.AddListener(ShowFlashlights);
        charactersTab.onClick.AddListener(ShowCharacters);
#if UNITY_EDITOR
        details.ActionButton.onClick.AddListener(ApplyTestAction);
#endif
        if (!initialized) BindRows();
        ApplyCategory(activeCategory);
        editorDirty = false;
        if (CanInteract && EventSystem.current != null)
            for (int i = 0; i < rows.Count; i++)
                if (products[i].Category == activeCategory)
                {
                    EventSystem.current.SetSelectedGameObject(rows[i].gameObject);
                    break;
                }
    }

    private bool ValidateReferences()
    {
        if (catalog == null || listItemPrefab == null || menu == null || layout == null ||
            details == null || content == null || scroll == null || inputGroup == null ||
            balance == null || close == null || balanceCoin == null || frontPreview == null || sidePreview == null ||
            flashlightsTab == null || charactersTab == null)
        {
            Debug.LogError("[ShopPanelUI] Не назначена ссылка в разделе «Постоянные элементы сцены».", this);
            return false;
        }
        if (!layout.IsConfigured || !listItemPrefab.IsConfigured)
        {
            Debug.LogError("[ShopPanelUI] Не настроены ShopLayoutUI или ссылки внутри ShopListItem.", this);
            return false;
        }
        if (!catalog.TryValidate(out string error) || !details.TryValidate(out error))
        {
            Debug.LogError("[ShopPanelUI] " + error, this);
            return false;
        }
        return true;
    }

    private void BindRows()
    {
        // В сцене уже есть экземпляры одного префаба обеих категорий для просмотра без Play Mode.
        // Повторно используем их; при расширении каталога клонируется только строка.
        ShopItemUI[] authored = content.GetComponentsInChildren<ShopItemUI>(true);
        var used = new HashSet<ShopItemUI>();
        foreach (ShopProduct product in catalog.Products)
        {
            if (!IsSupportedCategory(product.Category)) continue;
            ShopItemUI row = null;
            foreach (ShopItemUI candidate in authored)
                if (!used.Contains(candidate) && candidate.PreviewProductId == product.Id && candidate.IsConfigured)
                { row = candidate; break; }
            if (row == null) row = Instantiate(listItemPrefab, content, false);
            used.Add(row);
            row.gameObject.SetActive(true);
            row.transform.SetSiblingIndex(rows.Count);
            row.Bind(product, catalog, SelectProduct, EnsureVisible);
            products.Add(product);
            rows.Add(row);
        }
        foreach (ShopItemUI unused in authored)
            if (!used.Contains(unused)) unused.gameObject.SetActive(false);
        balanceCoin.texture = catalog.CoinIcon;
        initialized = true;
    }

    private void OnDisable()
    {
        if (!subscribed) return;
        subscribed = false;
        Wallet.Changed -= Refresh;
        YG2.onGetSDKData -= Refresh;
        if (close != null) close.onClick.RemoveListener(Close);
        if (flashlightsTab != null) flashlightsTab.onClick.RemoveListener(ShowFlashlights);
        if (charactersTab != null) charactersTab.onClick.RemoveListener(ShowCharacters);
        if (details != null && details.BackButton != null)
            details.BackButton.onClick.RemoveListener(BackToList);
#if UNITY_EDITOR
        if (details != null && details.ActionButton != null)
            details.ActionButton.onClick.RemoveListener(ApplyTestAction);
#endif
        if (scroll != null) scroll.StopMovement();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
            EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
            EventSystem.current.SetSelectedGameObject(null);
        ready = false;
    }

    private void Update()
    {
        if (!Application.IsPlaying(gameObject))
        {
            if (editorDirty) RefreshEditorPreview();
            return;
        }
        if (!ready) return;
        if (editorDirty)
        {
            editorDirty = false;
            equipped = ResolveEquipped(activeCategory);
            Refresh();
        }
        bool allow = CanInteract;
        if (inputGroup.interactable != allow) inputGroup.interactable = allow;
        if (scroll.enabled != allow) scroll.enabled = allow;
        if (!allow) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (detailOpen) BackToList(); else Close();
            return;
        }
        previewClock += Time.unscaledDeltaTime;
        UpdatePreviewFrame();
    }

    private void OnValidate() => editorDirty = true;

    [ContextMenu("Обновить образец карточки и превью")]
    private void RefreshEditorPreview()
    {
        editorDirty = false;
        if (Application.IsPlaying(gameObject) || catalog == null || details == null ||
            content == null || frontPreview == null || sidePreview == null) return;
        if (!catalog.TryValidate(out _) || !details.TryValidate(out _)) return;
        if (!IsSupportedCategory(editorCategory)) return;
        ShopProduct baseline = catalog.Find(catalog.GetStarterId(editorCategory));
        ShopProduct sample = catalog.Find(editorProductId);
        if (sample == null || sample.Category != editorCategory) sample = baseline;
        if (sample == null || baseline == null) return;
        foreach (ShopItemUI row in content.GetComponentsInChildren<ShopItemUI>(true))
        {
            ShopProduct item = catalog.Find(row.PreviewProductId);
            row.gameObject.SetActive(item != null && item.Category == editorCategory);
        }
        content.anchoredPosition = Vector2.zero;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        selected = sample;
        equipped = baseline;
        bool starter = sample == baseline;
        details.Show(sample, baseline, starter ? ShopItemState.Equipped : ShopItemState.NotOwnedAffordable);
        ResetPreview(); // Только первый кадр. Нет таймеров, Wallet или YG2 в edit mode.
    }

    private ShopItemState GetState(ShopProduct product)
    {
#if UNITY_EDITOR
        if (IsEditorTestMode)
        {
            EnsureTestSession();
            return ShopProduct.GetState(testOwnedIds.Contains(product.Id),
                product.Id == testEquippedIds[product.Category], product.Price, testBalance);
        }
#endif
        bool starter = product.Id == catalog.GetStarterId(product.Category);
        return ShopProduct.GetState(starter, product == ResolveEquipped(product.Category), product.Price, CurrentBalance);
    }

    private void Refresh()
    {
        if (!ready || equipped == null) return;
        balance.text = CurrentBalance + " M";
        for (int i = 0; i < rows.Count; i++)
            rows[i].Refresh(GetState(products[i]), detailOpen && products[i] == selected);
        if (selected != null) details.Show(selected, equipped, GetState(selected),
            IsPurchaseAllowed(selected), IsEquipAllowed(selected));
    }

    // Точки подключения будущих правил настоящего инвентаря.
    // Пока неготовые механики разрешены только внутри изолированного Editor-теста.
    private bool IsPurchaseAllowed(ShopProduct product) => product != null &&
        IsSupportedCategory(product.Category) && IsEditorTestMode;
    private bool IsEquipAllowed(ShopProduct product) => product != null &&
        IsSupportedCategory(product.Category) && IsEditorTestMode;

    private static bool IsSupportedCategory(ShopCategory category) =>
        category == ShopCategory.Flashlights || category == ShopCategory.Characters;

    private void ShowFlashlights() => SwitchCategory(ShopCategory.Flashlights);
    private void ShowCharacters() => SwitchCategory(ShopCategory.Characters);

    private void SwitchCategory(ShopCategory category)
    {
        if (!CanInteract || !IsSupportedCategory(category) || activeCategory == category) return;
        categoryScroll[activeCategory] = content.anchoredPosition.y;
        ApplyCategory(category);
    }

    private void ApplyCategory(ShopCategory category)
    {
        scroll.StopMovement();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
            EventSystem.current.currentSelectedGameObject.transform.IsChildOf(content))
            EventSystem.current.SetSelectedGameObject(null);
        activeCategory = category;
        detailOpen = false;
        layout.SetDetailed(false);
        equipped = ResolveEquipped(category);
        selected = equipped;
        for (int i = 0; i < rows.Count; i++)
            rows[i].gameObject.SetActive(products[i].Category == category);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        categoryScroll.TryGetValue(category, out float offset);
        content.anchoredPosition = new Vector2(0f,
            Mathf.Clamp(offset, 0f, Mathf.Max(0f, content.rect.height - scroll.viewport.rect.height)));
        Refresh(); // Даже скрытая карточка уже содержит данные новой категории.
        ResetPreview();
    }

    private void SelectProduct(ShopProduct product)
    {
        if (!CanInteract || product.Category != activeCategory) return;
        scroll.StopMovement();
        selected = product;
        detailOpen = true;
        layout.SetDetailed(true);
        Refresh();
        ResetPreview();
    }

    private void BackToList()
    {
        if (!CanInteract) return;
        scroll.StopMovement();
        detailOpen = false;
        layout.SetDetailed(false);
        Refresh();
        int index = products.IndexOf(selected);
        if (index >= 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(rows[index].gameObject);
    }

    private void Close()
    {
        if (isActiveAndEnabled && !YG2.isPauseGame && !YG2.nowAdsShow && menu != null) menu.CloseShop();
    }

    private void ResetPreview()
    {
        previewClock = 0f;
        previousFrame = -1;
        frontPreview.sprite = null;
        sidePreview.sprite = null;
        sidePreview.gameObject.SetActive(false);
        frontPreview.preserveAspect = true;
        sidePreview.preserveAspect = true;
        bool hasSide = selected.PreviewSide != null && selected.PreviewSide.Length > 0;
        PlacePreview(frontPreview.rectTransform, hasSide ? frontPosition : singlePosition, selected.PreviewSize);
        PlacePreview(sidePreview.rectTransform, sidePosition, selected.PreviewSize);
        UpdatePreviewFrame();
    }

    private static void PlacePreview(RectTransform rect, Vector2 position, float size)
    {
        rect.anchorMin = rect.anchorMax = position;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * size;
    }

    private void UpdatePreviewFrame()
    {
        if (selected == null) return;
        int frame = Mathf.FloorToInt(previewClock * selected.PreviewFramesPerSecond);
        if (frame == previousFrame) return;
        previousFrame = frame;
        Sprite[] front = selected.PreviewFront;
        frontPreview.sprite = front[frame % front.Length];
        Sprite[] side = selected.PreviewSide;
        bool hasSide = side != null && side.Length > 0;
        sidePreview.gameObject.SetActive(hasSide);
        if (hasSide) sidePreview.sprite = side[frame % side.Length];
    }

    private void EnsureVisible(ShopItemUI row, BaseEventData eventData)
    {
        // Только навигация клавиатурой/геймпадом. Клик по частично видимой строке
        // и возврат фокуса после «Назад» не должны прокручивать список.
        if (!CanInteract || !(eventData is AxisEventData)) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        RectTransform viewport = scroll.viewport;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, row.Rect);
        float offset = content.anchoredPosition.y;
        if (bounds.max.y > viewport.rect.yMax) offset -= bounds.max.y - viewport.rect.yMax;
        else if (bounds.min.y < viewport.rect.yMin) offset += viewport.rect.yMin - bounds.min.y;
        scroll.StopMovement();
        content.anchoredPosition = new Vector2(0f,
            Mathf.Clamp(offset, 0f, Mathf.Max(0f, content.rect.height - viewport.rect.height)));
    }
}
