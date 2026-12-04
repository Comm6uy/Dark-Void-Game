using TMPro;
using UnityEngine;

public class LevelTimerUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Опционально: отдельный текст рядом с таймером для всплывающего +30s")]
    [SerializeField] private TMP_Text bonusPopupText;

    [Header("Цвета")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color bonusColor = new Color(0.35f, 1f, 0.45f, 1f);

    [Header("Эффекты")]
    [SerializeField] private float pulseSpeed = 6f;
    [SerializeField] private float pulseScaleAmount = 0.08f;
    [SerializeField] private float bonusFlashDuration = 1.2f;

    private int lastDisplayedSeconds = -1;
    private bool isWarningActive = false;
    private float bonusFlashTimer = 0f;
    private Vector3 defaultScale = Vector3.one;

    void Awake()
    {
        if (timerText == null)
            timerText = GetComponent<TMP_Text>();

        if (timerText != null)
            defaultScale = timerText.rectTransform.localScale;

        if (bonusPopupText != null)
            bonusPopupText.gameObject.SetActive(false);
    }

    void Start()
    {
        if (GameManager.Instance == null) return;

        GameManager.Instance.OnTimerChanged += HandleTimerChanged;
        GameManager.Instance.OnTimeAdded += HandleTimeAdded;

        // Сразу выставляем стартовое время, чтобы не мелькал текст-заглушка
        float startTime = GameManager.Instance.CurrentTime;
        HandleTimerChanged(startTime, startTime <= GameManager.Instance.WarningThreshold);
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;

        GameManager.Instance.OnTimerChanged -= HandleTimerChanged;
        GameManager.Instance.OnTimeAdded -= HandleTimeAdded;
    }

    void Update()
    {
        if (timerText == null) return;

        // Подсветка при добавлении времени от бустера
        if (bonusFlashTimer > 0f)
        {
            bonusFlashTimer -= Time.unscaledDeltaTime;
            timerText.color = bonusColor;

            if (bonusFlashTimer <= 0f)
            {
                timerText.color = isWarningActive ? warningColor : normalColor;
                if (bonusPopupText != null)
                    bonusPopupText.gameObject.SetActive(false);
            }
        }

        // Пульсация в последние секунды
        if (isWarningActive && Time.timeScale > 0f)
        {
            float scaleOffset = Mathf.Sin(Time.time * pulseSpeed) * pulseScaleAmount;
            timerText.rectTransform.localScale = defaultScale * (1f + scaleOffset);
        }
        else
        {
            timerText.rectTransform.localScale = defaultScale;
        }
    }

    private void HandleTimerChanged(float remainingTime, bool isWarning)
    {
        isWarningActive = isWarning;

        if (bonusFlashTimer <= 0f && timerText != null)
            timerText.color = isWarning ? warningColor : normalColor;

        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, remainingTime));
        if (totalSeconds == lastDisplayedSeconds) return;

        lastDisplayedSeconds = totalSeconds;
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        if (timerText != null)
            timerText.text = $"{minutes:00}:{seconds:00}";
    }

    private void HandleTimeAdded(float amount)
    {
        bonusFlashTimer = bonusFlashDuration;

        if (bonusPopupText != null)
        {
            bonusPopupText.text = $"+{Mathf.RoundToInt(amount)}s";
            bonusPopupText.color = bonusColor;
            bonusPopupText.gameObject.SetActive(true);
        }
    }
}