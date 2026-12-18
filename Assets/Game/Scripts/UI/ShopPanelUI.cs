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
    [SerializeField] private RawImage balanceCoin;
    [SerializeField] private Image frontPreview, sidePreview;
    [Header("Позиции видов внутри превью (0..1)")]
    [SerializeField] private Vector2 frontPosition = new Vector2(0.28f, 0.5f);
    [SerializeField] private Vector2 sidePosition = new Vector2(0.72f, 0.5f);
    [SerializeField] private Vector2 singlePosition = new Vector2(0.5f, 0.5f);
    [Header("Образец карточки и превью в редакторе (не экипировка)")]
    [SerializeField] private string editorProductId = "flashlight.classic";
#if UNITY_EDITOR
    [Header("Временный тест интерфейса — только Unity Editor")]
    [Tooltip("Покупки, баланс и экипировка только в памяти текущего Play-сеанса. Не меняет Wallet и сохранения.")]
    [SerializeField] private bool editorTestMode;
    [SerializeField, Min(0)] private int editorTestStartingBalance = 3000;
    private readonly HashSet<string> testOwnedIds = new HashSet<string>();
    private bool testInitialized;
    private int testBalance;
    private string testEquippedId;
#endif
    private bool editorDirty = true;
    private readonly List<ShopItemUI> rows = new List<ShopItemUI>();
    private readonly List<ShopProduct> flashlights = new List<ShopProduct>();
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

    private ShopProduct ResolveEquipped()
    {
#if UNITY_EDITOR
        if (IsEditorTestMode)
        {
            EnsureTestSession();
            return catalog.Find(testEquippedId);
        }
#endif
        return catalog.Find(catalog.StarterFlashlightId);
    }

#if UNITY_EDITOR
    private void EnsureTestSession()
    {
        if (testInitialized) return;
        testBalance = Mathf.Max(0, editorTestStartingBalance);
        testOwnedIds.Clear();
        testOwnedIds.Add(catalog.StarterFlashlightId);
        testEquippedId = catalog.StarterFlashlightId;
        testInitialized = true;
    }

    [ContextMenu("Сбросить тестовые покупки и баланс")]
    private void ResetTestPurchases()
    {
        testInitialized = false;
        testOwnedIds.Clear();
        testEquippedId = null;
        if (Application.IsPlaying(gameObject) && ready)
        {
            equipped = ResolveEquipped();
            Refresh();
        }
        else editorDirty = true;
    }

    // В том числе при отключённой перезагрузке домена: не переносим тест между Play-сеансами.
    private void OnApplicationQuit()
    {
        testInitialized = false;
        testOwnedIds.Clear();
        testEquippedId = null;
    }

    private void ApplyTestAction()
    {
        if (!IsEditorTestMode || !CanInteract || !detailOpen || selected == null) return;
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
            testEquippedId = selected.Id;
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
#if UNITY_EDITOR
        details.ActionButton.onClick.AddListener(ApplyTestAction);
#endif
        if (!initialized) BindRows();
        equipped = ResolveEquipped();
        selected = equipped;
        detailOpen = false;
        layout.SetDetailed(false);
        scroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
        Refresh();
        ResetPreview();
        editorDirty = false;
        if (CanInteract && rows.Count > 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(rows[0].gameObject);
    }

    private bool ValidateReferences()
    {
        if (catalog == null || listItemPrefab == null || menu == null || layout == null ||
            details == null || content == null || scroll == null || inputGroup == null ||
            balance == null || close == null || balanceCoin == null || frontPreview == null || sidePreview == null)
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
        // В сцене уже есть восемь экземпляров одного префаба для просмотра без Play Mode.
        // Повторно используем их; при расширении каталога клонируется только строка.
        ShopItemUI[] authored = content.GetComponentsInChildren<ShopItemUI>(true);
        var used = new HashSet<ShopItemUI>();
        foreach (ShopProduct product in catalog.Products)
        {
            if (product.Category != ShopCategory.Flashlights) continue;
            ShopItemUI row = null;
            foreach (ShopItemUI candidate in authored)
                if (!used.Contains(candidate) && candidate.PreviewProductId == product.Id && candidate.IsConfigured)
                { row = candidate; break; }
            if (row == null) row = Instantiate(listItemPrefab, content, false);
            used.Add(row);
            row.gameObject.SetActive(true);
            row.transform.SetSiblingIndex(rows.Count);
            row.Bind(product, catalog, SelectProduct, EnsureVisible);
            flashlights.Add(product);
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
            equipped = ResolveEquipped();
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
            frontPreview == null || sidePreview == null) return;
        if (!catalog.TryValidate(out _) || !details.TryValidate(out _)) return;
        ShopProduct sample = catalog.Find(editorProductId);
        ShopProduct baseline = catalog.Find(catalog.StarterFlashlightId);
        if (sample == null || sample.Category != ShopCategory.Flashlights || baseline == null) return;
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
                product.Id == testEquippedId, product.Price, testBalance);
        }
#endif
        bool starter = product.Id == catalog.StarterFlashlightId;
        return ShopProduct.GetState(starter, product == equipped, product.Price, CurrentBalance);
    }

    private void Refresh()
    {
        if (!ready || equipped == null) return;
        balance.text = CurrentBalance + " M";
        for (int i = 0; i < rows.Count; i++)
            rows[i].Refresh(GetState(flashlights[i]), detailOpen && flashlights[i] == selected);
        if (selected != null) details.Show(selected, equipped, GetState(selected),
            IsPurchaseAllowed(selected), IsEquipAllowed(selected));
    }

    // Точки подключения будущих правил настоящего инвентаря.
    // Пока неготовые механики разрешены только внутри изолированного Editor-теста.
    private bool IsPurchaseAllowed(ShopProduct product) => product != null && IsEditorTestMode;
    private bool IsEquipAllowed(ShopProduct product) => product != null && IsEditorTestMode;

    private void SelectProduct(ShopProduct product)
    {
        if (!CanInteract) return;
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
        int index = flashlights.IndexOf(selected);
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
