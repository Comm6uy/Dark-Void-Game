using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YG;

/// <summary>
/// Визуал существующего экрана смерти. Запускается явно из GameOver, а не OnEnable:
/// этот же старый компонент есть на VictoryScreen, который менять нельзя.
/// </summary>
public class DeathScreen : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private DeathScreenSettings settings;

    private GameManager gameManager;
    private CanvasGroup screenGroup, blackGroup, staticGroup, quoteGroup;
    private CanvasGroup firstLineGroup, secondLineGroup, panelGroup, linesGroup;
    private RectTransform contentRoot;
    private Button reviveButton;
    private TMP_Text statusText;
    private TMP_FontAsset ownedQuoteFont;
    private DeathInterferenceUI television, horizontal;
    private Coroutine sequence;
    private bool built, running, ready, leaving, reviving, subscribed;
    private bool adPending, adOpened, adClosed, adFailed, rewardGranted;
    private string requestId;
    private float requestElapsed, closedElapsed;
    private bool layoutValid;
    private Vector2 previousLayoutSize;
    private Rect previousSafeArea;
    private static bool ExternalPause => YG2.isPauseGame || YG2.nowAdsShow;

    public void BeginDeathSequence(GameManager owner)
    {
        if (running || owner == null || !owner.IsGameOver || settings == null) return;
        gameManager = owner;
        if (!built && !BuildView())
        {
            Debug.LogError("[DeathScreen] Не удалось настроить экран смерти.", this);
            return;
        }
        running = true;
        ready = leaving = reviving = false;
        transform.SetAsLastSibling();
        screenGroup.alpha = 1f;
        screenGroup.blocksRaycasts = true;
        screenGroup.interactable = false;
        blackGroup.alpha = staticGroup.alpha = quoteGroup.alpha = 0f;
        firstLineGroup.alpha = secondLineGroup.alpha = panelGroup.alpha = linesGroup.alpha = 0f;
        television.gameObject.SetActive(true);
        horizontal.gameObject.SetActive(false);
        television.ResetAnimation();
        horizontal.ResetAnimation();
        statusText.text = "";
        SubscribeAds();
        SetButtons(false);
        ShowDeathCursor();
        UpdateLayout();
        sequence = StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        yield return Fade(blackGroup, 1f, settings.blackoutFade);
        yield return Hold(settings.blackHold);
        yield return Fade(staticGroup, 1f, settings.staticFadeIn);
        yield return Hold(settings.staticHold);
        yield return Fade(quoteGroup, 1f, settings.quoteFadeIn);
        yield return Hold(settings.quoteHold);
        // Цитата и телевизионный шум исчезают вместе, чёрная подложка остаётся.
        yield return FadeStaticOut();
        television.gameObject.SetActive(false);
        horizontal.gameObject.SetActive(true);
        yield return Fade(linesGroup, settings.horizontalOpacity, settings.transitionHold);
        yield return Fade(firstLineGroup, 1f, settings.firstLineFadeIn);
        yield return Hold(settings.firstLineHold);
        yield return Fade(secondLineGroup, 1f, settings.secondLineFadeIn);
        yield return Hold(settings.secondLineHold);
        yield return Fade(panelGroup, 1f, settings.panelFadeIn);
        ready = true;
        sequence = null;
        RefreshButtons();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private IEnumerator FadeStaticOut()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0f, settings.staticFadeOut);
        while (elapsed < duration)
        {
            if (!ExternalPause) elapsed += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            quoteGroup.alpha = staticGroup.alpha = alpha;
            yield return null;
        }
        quoteGroup.alpha = staticGroup.alpha = 0f;
    }

    private static IEnumerator Fade(CanvasGroup group, float target, float duration)
    {
        float start = group.alpha;
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0f, duration))
        {
            if (!ExternalPause) elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(start, target,
                Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        group.alpha = target;
    }

    private static IEnumerator Hold(float duration)
    {
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0f, duration))
        {
            if (!ExternalPause) elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void Update()
    {
        if (!running) return;
        ShowDeathCursor();
        UpdateLayout();
        if (adPending)
        {
            if (!adOpened && !ExternalPause) requestElapsed += Time.unscaledDeltaTime;
            if (adClosed && !ExternalPause) closedElapsed += Time.unscaledDeltaTime;
            // Close приходит ДО PauseGame(false) в YG2. Не возобновляемся внутри callback.
            if (!ExternalPause && PauseGameYG.inst == null)
            {
                if (adClosed && rewardGranted)
                {
                    adPending = false;
                    reviving = true;
                    sequence = StartCoroutine(ReturnToGame());
                }
                else if (adFailed || (!adOpened && requestElapsed >= settings.adOpenTimeout))
                    FinishAdFailure("Реклама недоступна. Попробуй ещё раз.");
                else if (adClosed && closedElapsed >= 0.25f)
                    FinishAdFailure("Реклама не досмотрена.");
            }
        }
        RefreshButtons();
    }

    private bool CanClick => ready && !leaving && !reviving && !adPending &&
                             !ExternalPause && PauseGameYG.inst == null &&
                             gameManager != null && gameManager.IsGameOver;

    public void RestartLevel()
    {
        if (!CanClick) return;
        leaving = true;
        SetButtons(false);
        gameManager.RestartLevel();
    }

    public void BackToMenu()
    {
        if (!CanClick) return;
        leaving = true;
        SetButtons(false);
        gameManager.BackToMenu();
    }

    public void RequestRevive()
    {
        if (!CanClick || !gameManager.CanRevive) return;
        adPending = true;
        adOpened = adClosed = adFailed = rewardGranted = false;
        requestElapsed = closedElapsed = 0f;
        // Поздний callback отменённого запроса не относится к следующему запросу.
        requestId = settings.reviveRewardId + "_" + Guid.NewGuid().ToString("N");
        statusText.text = "Ожидание рекламы...";
        SetButtons(false);
        // Используем только фильтрованное событие onRewardAdv. Перегрузка с null
        // также сбрасывает возможный старый callback отменённой рекламы в YG2.
        try { YG2.RewardedAdvShow(requestId, null); }
        catch (Exception exception)
        {
            adFailed = true;
            Debug.LogException(exception, this);
        }
    }

    private void RewardReceived(string id)
    {
        if (adPending && id == requestId) rewardGranted = true;
    }

    private void AdOpened() { if (adPending) adOpened = true; }
    private void AdClosed() { if (adPending) adClosed = true; }
    private void AdFailed() { if (adPending) adFailed = true; }

    private void FinishAdFailure(string message)
    {
        adPending = false;
        rewardGranted = false;
        requestId = null;
        statusText.text = message;
        RefreshButtons();
    }

    private IEnumerator ReturnToGame()
    {
        statusText.text = "";
        SetButtons(false);
        yield return Fade(screenGroup, 0f, settings.returnToGameFade);
        while (ExternalPause || PauseGameYG.inst != null) yield return null;
        // Защита на 2 игровых секунды начинается ТОЛЬКО после исчезновения экрана.
        if (gameManager != null && gameManager.TryRevive()) yield break;
        screenGroup.alpha = 1f;
        reviving = false;
        sequence = null;
        statusText.text = "Не удалось возродиться.";
        RefreshButtons();
    }

    private void SetButtons(bool enabled)
    {
        if (screenGroup != null) screenGroup.interactable = enabled;
        if (restartButton != null) restartButton.interactable = enabled;
        if (menuButton != null) menuButton.interactable = enabled;
        if (reviveButton != null)
            reviveButton.interactable = enabled && gameManager != null && gameManager.CanRevive;
    }

    private void RefreshButtons() => SetButtons(CanClick);

    private static void ShowDeathCursor()
    {
        // Исходный курсор уже сохранён PauseMenuUI при событии смерти и будет
        // восстановлен им при возрождении. Не перезаписываем snapshot рекламы YG2.
        if (ExternalPause || PauseGameYG.inst != null) return;
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;
    }

    private void SubscribeAds()
    {
        if (subscribed) return;
        subscribed = true;
        YG2.onRewardAdv += RewardReceived;
        YG2.onOpenRewardedAdv += AdOpened;
        YG2.onCloseRewardedAdv += AdClosed;
        YG2.onErrorRewardedAdv += AdFailed;
    }

    private void OnDisable()
    {
        if (sequence != null) StopCoroutine(sequence);
        sequence = null;
        if (subscribed)
        {
            YG2.onRewardAdv -= RewardReceived;
            YG2.onOpenRewardedAdv -= AdOpened;
            YG2.onCloseRewardedAdv -= AdClosed;
            YG2.onErrorRewardedAdv -= AdFailed;
            subscribed = false;
        }
        running = ready = adPending = rewardGranted = reviving = leaving = false;
        requestId = null;
        if (screenGroup != null)
        {
            screenGroup.alpha = 0f;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
        }
    }

    private bool BuildView()
    {
        if (settings.inkfree == null || settings.panelFrame == null || settings.buttonFrame == null ||
            settings.adIcon == null || settings.interferenceShader == null ||
            settings.televisionNoise == null || settings.horizontalNoise == null ||
            settings.horizontalNoise.Length == 0)
            return false;
        foreach (Texture2D texture in settings.horizontalNoise)
            if (texture == null) return false;
        // Существующие кнопки находятся на DeathScreen. На VictoryScreen этот код не вызывается.
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                string method = button.onClick.GetPersistentMethodName(i);
                if (method == "RestartLevel") restartButton = button;
                if (method == "BackToMenu") menuButton = button;
            }
        }
        if (restartButton == null || menuButton == null) return false;
        foreach (Text legacy in GetComponentsInChildren<Text>(true)) legacy.enabled = false;
        Image oldBackground = GetComponent<Image>();
        if (oldBackground != null) oldBackground.color = Color.clear;
        screenGroup = GetComponent<CanvasGroup>();
        if (screenGroup == null) screenGroup = gameObject.AddComponent<CanvasGroup>();

        Image black = NewImage("Blackout", transform, null, Color.black);
        Stretch(black.rectTransform);
        black.raycastTarget = true;
        blackGroup = Group(black.gameObject);
        var noise = NewNoise("TelevisionStatic", new[] { settings.televisionNoise },
            settings.televisionFramesPerSecond);
        television = noise;
        staticGroup = Group(noise.gameObject);
        horizontal = NewNoise("HorizontalInterference", settings.horizontalNoise,
            settings.horizontalFramesPerSecond);
        linesGroup = Group(horizontal.gameObject);

        contentRoot = NewRect("DeathContent", transform, new Vector2(1100f, 900f), Vector2.zero);
        Image quote = NewImage("QuoteBackground", contentRoot, null, Color.white);
        Place(quote.rectTransform, new Vector2(730f, 104f), Vector2.zero);
        quoteGroup = Group(quote.gameObject);
        TMP_FontAsset quoteFont = settings.inkfree;
        if (settings.quoteSourceFont != null)
        {
            ownedQuoteFont = TMP_FontAsset.CreateFontAsset(settings.quoteSourceFont);
            if (ownedQuoteFont != null) quoteFont = ownedQuoteFont;
        }
        TMP_Text quoteText = NewText("Quote", quote.transform,
            "Блаженны те, кто полагает\nсчастие своё в неведении", 30f, Color.black, quoteFont);
        Stretch(quoteText.rectTransform, 12f);
        TMP_Text first = NewText("FirstLine", contentRoot, "Тьма поглотила тебя...", 48f, Color.white);
        Place(first.rectTransform, new Vector2(1050f, 90f), new Vector2(0f, 320f));
        firstLineGroup = Group(first.gameObject);
        TMP_Text second = NewText("SecondLine", contentRoot, "Но эхо ещё раздаётся...", 44f, Color.white);
        Place(second.rectTransform, new Vector2(1050f, 90f), new Vector2(0f, 220f));
        secondLineGroup = Group(second.gameObject);

        Image frame = NewImage("DefeatPanel", contentRoot, settings.panelFrame, Color.white);
        Place(frame.rectTransform, new Vector2(620f, 580f), new Vector2(0f, -160f));
        panelGroup = Group(frame.gameObject);
        ConfigureButton(restartButton, frame.transform, "Пройти заново", 175f, RestartLevel);
        reviveButton = NewRect("ReviveButton", frame.transform, Vector2.zero, Vector2.zero)
            .gameObject.AddComponent<Button>();
        ConfigureButton(reviveButton, frame.transform, "Возродиться", 0f, RequestRevive);
        ConfigureButton(menuButton, frame.transform, "В меню", -175f, BackToMenu);
        TMP_Text adHint = NewText("AdHint", frame.transform, "просмотр рекламы", 22f, Color.white);
        Place(adHint.rectTransform, new Vector2(240f, 36f), new Vector2(-14f, -63f));
        Image icon = NewImage("AdIcon", frame.transform, settings.adIcon, Color.white);
        Place(icon.rectTransform, new Vector2(25f, 25f), new Vector2(115f, -63f));
        icon.preserveAspect = true;
        statusText = NewText("AdStatus", frame.transform, "", 21f, Color.white);
        Place(statusText.rectTransform, new Vector2(500f, 58f), new Vector2(0f, -245f));
        built = true;
        return true;
    }

    private DeathInterferenceUI NewNoise(string name, Texture2D[] textures, float fps)
    {
        RectTransform rect = NewRect(name, transform, Vector2.zero, Vector2.zero);
        Stretch(rect);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var animation = rect.gameObject.AddComponent<DeathInterferenceUI>();
        animation.Initialize(settings.interferenceShader, textures, fps);
        return animation;
    }

    private void ConfigureButton(Button button, Transform parent, string text, float y,
        UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        Place(rect, new Vector2(330f, 76f), new Vector2(0f, y));
        Image image = button.GetComponent<Image>();
        if (image == null) image = button.gameObject.AddComponent<Image>();
        image.sprite = settings.buttonFrame;
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.raycastTarget = true;
        image.raycastPadding = new Vector4(-12f, -12f, -12f, -12f);
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f);
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        // Заменяем событие экземпляра целиком, не добавляем дубли поверх Inspector callbacks.
        // Конечные действия по-прежнему выполняют прежние методы GameManager.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        TMP_Text label = NewText("Label", rect, text, 38f, Color.white);
        Stretch(label.rectTransform, 8f);
    }

    private TMP_Text NewText(string name, Transform parent, string text, float size,
        Color color, TMP_FontAsset font = null)
    {
        RectTransform rect = NewRect(name, parent, Vector2.zero, Vector2.zero);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font != null ? font : settings.inkfree;
        label.text = text;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.75f;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rect = NewRect(name, parent, Vector2.zero, Vector2.zero);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        Place(rect, size, position);
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static CanvasGroup Group(GameObject target) => target.AddComponent<CanvasGroup>();

    private void UpdateLayout()
    {
        if (contentRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 size = ((RectTransform)transform).rect.size;
        Rect safe = Screen.safeArea;
        if (layoutValid && size == previousLayoutSize && safe == previousSafeArea) return;
        layoutValid = true;
        previousLayoutSize = size;
        previousSafeArea = safe;
        Vector2 available = new Vector2(size.x * safe.width / Screen.width,
            size.y * safe.height / Screen.height);
        float scale = Mathf.Min(1f, Mathf.Min(available.x / 1180f, available.y / 970f));
        contentRoot.localScale = new Vector3(scale, scale, 1f);
        contentRoot.anchoredPosition = new Vector2(
            (safe.center.x / Screen.width - 0.5f) * size.x,
            (safe.center.y / Screen.height - 0.5f) * size.y);
    }

    private void OnDestroy()
    {
        if (ownedQuoteFont == null) return;
        foreach (Texture2D texture in ownedQuoteFont.atlasTextures)
            if (texture != null) Destroy(texture);
        if (ownedQuoteFont.material != null) Destroy(ownedQuoteFont.material);
        Destroy(ownedQuoteFont);
    }
}
