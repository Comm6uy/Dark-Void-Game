using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YG;

/// <summary>Редактируемое окно победы. Только отображает уже зачисленный результат.</summary>
[RequireComponent(typeof(Canvas))]
public sealed class VictoryScreenUI : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Image backdrop;
    [SerializeField] private TMP_Text timeText, enemiesText, rewardText;
    [SerializeField] private RectTransform rewardRow, rewardPlus, rewardCoin;
    [SerializeField, Min(0f)] private float rewardSpacing = 10f;
    [SerializeField] private Button menuButton, levelsButton, restartButton;
    [Header("Оригинальные кадры chelik_win, по порядку")]
    [SerializeField] private RawImage animationImage;
    [SerializeField] private Texture2D[] animationFrames = new Texture2D[12];
    [SerializeField, Min(0.01f)] private float frameInterval = 0.3f;
    [Header("Переход через чёрный экран")]
    [SerializeField] private CanvasGroup transitionGroup;
    [SerializeField, Min(0f)] private float fadeDuration = 0.6f;
    [SerializeField, Min(0f)] private float blackHold = 0.6f;

    private enum Destination { Menu, Levels, Restart }
    private bool leaving;
    private double animationElapsed;
    private int currentFrame = -1;
    private static bool ExternalPause =>
        YG2.isPauseGame || YG2.nowAdsShow || PauseGameYG.inst != null;

    private void Awake()
    {
        menuButton.onClick.AddListener(BackToMenu);
        levelsButton.onClick.AddListener(BackToLevels);
        restartButton.onClick.AddListener(RestartLevel);
    }

    private void OnEnable()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        leaving = false;
        animationElapsed = 0d;
        currentFrame = -1;
        panelGroup.alpha = 1f;
        backdrop.enabled = true;
        transitionGroup.alpha = 0f;
        transitionGroup.blocksRaycasts = false;
        SetFrame(0);
        RefreshResult();
        SetButtons(!ExternalPause);
        ShowCursor();
        // Не наследуем выбранную кнопку старого окна/паузы.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void RefreshResult()
    {
        if (gameManager == null) return;
        LevelRunStatistics result = gameManager.RunStatistics;
        timeText.text = "Времени потрачено: " + LevelRunStatistics.FormatTime(result.ActiveSeconds);
        enemiesText.text = "Существ изгнано: " +
                           result.SuccessfulEnemyActions.ToString(CultureInfo.InvariantCulture);
        rewardText.text = result.BankedCoins.ToString(CultureInfo.InvariantCulture) + " М";

        // Сумма не обрезается при переходе от двух цифр к большим значениям.
        RectTransform amount = rewardText.rectTransform;
        float amountWidth = rewardText.GetPreferredValues(rewardText.text).x;
        amount.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, amountWidth);
        float width = rewardPlus.rect.width + rewardSpacing + amountWidth +
                      rewardSpacing + rewardCoin.rect.width;
        rewardRow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        rewardPlus.anchoredPosition = new Vector2(rewardPlus.rect.width * 0.5f, 0f);
        amount.anchoredPosition = new Vector2(rewardPlus.rect.width + rewardSpacing + amountWidth * 0.5f, 0f);
        rewardCoin.anchoredPosition = new Vector2(width - rewardCoin.rect.width * 0.5f, 0f);
    }

    private void Update()
    {
        ShowCursor();
        if (!leaving)
        {
            SetButtons(!ExternalPause);
            if (!ExternalPause && currentFrame < animationFrames.Length - 1)
            {
                animationElapsed += Time.unscaledDeltaTime;
                int index = (int)Math.Min(animationFrames.Length - 1,
                    Math.Floor(animationElapsed / Math.Max(0.01f, frameInterval)));
                SetFrame(index);
            }
        }
    }

    private static void ShowCursor()
    {
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;
    }

    private void SetFrame(int index)
    {
        if (animationImage == null || animationFrames.Length == 0 || currentFrame == index) return;
        currentFrame = index;
        animationImage.texture = animationFrames[index];
    }

    private void SetButtons(bool enabled)
    {
        menuButton.interactable = enabled;
        levelsButton.interactable = enabled;
        restartButton.interactable = enabled;
    }

    public void BackToMenu() => BeginTransition(Destination.Menu);
    public void BackToLevels() => BeginTransition(Destination.Levels);
    public void RestartLevel() => BeginTransition(Destination.Restart);

    private void BeginTransition(Destination destination)
    {
        if (leaving || ExternalPause || gameManager == null || !gameManager.IsLevelCompleted) return;
        leaving = true;
        SetButtons(false);
        transitionGroup.blocksRaycasts = true;
        StartCoroutine(Transition(destination));
    }

    private IEnumerator Transition(Destination destination)
    {
        yield return Fade(1f);
        panelGroup.alpha = 0f;
        backdrop.enabled = false;
        float elapsed = 0f;
        while (elapsed < blackHold || ExternalPause)
        {
            if (!ExternalPause) elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Корень — отдельный overlay Canvas в сцене. Он переживает только этот
        // переход, чтобы чёрная подложка исчезала уже поверх новой сцены.
        Scene sourceScene = gameObject.scene;
        bool savedAudioPause = AudioListener.pause;
        DontDestroyOnLoad(gameObject);
        Exception failure = null;
        try
        {
            if (destination == Destination.Restart)
                gameManager.RestartLevel();
            else
            {
                if (destination == Destination.Levels)
                    LevelSelectUI.RequestOpenOnNextMenu();
                gameManager.BackToMenu();
            }
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        if (failure != null)
        {
            if (destination == Destination.Levels)
                LevelSelectUI.RequestOpenOnNextMenu(false);
            if (sourceScene.IsValid() && sourceScene.isLoaded)
                SceneManager.MoveGameObjectToScene(gameObject, sourceScene);
            panelGroup.alpha = 1f;
            backdrop.enabled = true;
            Debug.LogException(failure, this);
        }
        else
        {
            // Новый забег не идёт под чёрным экраном. SetState также обновляет
            // сохранённое состояние помощника YG2 при рекламе во время загрузки.
            PauseGameYG.SetState(0f, savedAudioPause, true, CursorLockMode.None);
        }

        // Start новой сцены и снятие рекламной паузы должны завершиться до fade-in.
        yield return null;
        while (ExternalPause) yield return null;
        yield return Fade(0f);
        if (failure == null)
        {
            PauseGameYG.SetState(1f, savedAudioPause, true, CursorLockMode.None);
            Destroy(gameObject);
        }
        else
        {
            transitionGroup.blocksRaycasts = false;
            leaving = false;
            SetButtons(true);
        }
    }

    private IEnumerator Fade(float target)
    {
        float start = transitionGroup.alpha;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            if (!ExternalPause) elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeDuration));
            // Figma EASE_OUT: cubic-bezier(0, 0, .58, 1).
            transitionGroup.alpha = Mathf.Lerp(start, target, EaseOut(t));
            yield return null;
        }
        transitionGroup.alpha = target;
    }

    private static float EaseOut(float x)
    {
        float low = 0f, high = 1f;
        for (int i = 0; i < 12; i++)
        {
            float t = (low + high) * 0.5f;
            float curveX = 1.74f * (1f - t) * t * t + t * t * t;
            if (curveX < x) low = t;
            else high = t;
        }
        float u = (low + high) * 0.5f;
        return u * u * (3f - 2f * u);
    }

    private void OnDisable() => StopAllCoroutines();

    private void OnDestroy()
    {
        if (menuButton != null) menuButton.onClick.RemoveListener(BackToMenu);
        if (levelsButton != null) levelsButton.onClick.RemoveListener(BackToLevels);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartLevel);
    }
}
