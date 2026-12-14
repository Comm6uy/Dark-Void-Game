using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;

/// <summary>
/// Временно показывает баланс с ещё не зачисленным заработком и белую надпись +N.
/// Зачислением монет управляют Wallet и GameManager, а не UI.
/// </summary>
public class LevelCoinsUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private TMP_Text currentBalanceText;
    [SerializeField] private Image coinIcon;
    [SerializeField] private TMP_Text runEarningsText;
    [SerializeField] private TMP_Text plusSignText;

    [Header("Настройки отображения")]
    [Min(0f)]
    [SerializeField] private float earningsHoldDuration = 1.5f;
    [Min(0.01f)]
    [SerializeField] private float earningsFadeDuration = 0.5f;
    [Tooltip("Высота смахивания +N M вверх в единицах UI.")]
    [Min(0f)]
    [SerializeField] private float earningsRiseDistance = 40f;
    [Tooltip("Общий баланс исчезает на столько секунд позже заработка попытки.")]
    [Min(0f)]
    [SerializeField] private float balanceExtraDuration = 2.5f;

    public int SessionCoins => Wallet.SessionEarned;

    private int previousSessionEarned;
    private float earningsElapsed;
    private bool earningsVisible;
    private bool balanceVisible;
    private Vector4 runEarningsMargin;
    private Vector4 plusSignMargin;

    private void Awake()
    {
        if (runEarningsText != null)
            runEarningsMargin = runEarningsText.margin;
        if (plusSignText != null)
            plusSignMargin = plusSignText.margin;
    }

    private void OnEnable()
    {
        Wallet.Changed += HandleWalletChanged;
        previousSessionEarned = Wallet.SessionEarned;
        HideEarnings();
        HideBalance();
        earningsElapsed = 0f;
        UpdateText();
    }

    private void OnDisable()
    {
        Wallet.Changed -= HandleWalletChanged;
        HideEarnings();
        HideBalance();
    }

    private void Update()
    {
        // Используем игровое время: ручная пауза останавливает Time.timeScale.
        // Проверка YG также сохраняет надпись во время платформенной паузы/рекламы.
        if ((!earningsVisible && !balanceVisible) || YG2.isPauseGame || YG2.nowAdsShow) return;

        earningsElapsed += Time.deltaTime;
        float fadeProgress = Mathf.Clamp01(
            (earningsElapsed - earningsHoldDuration) / Mathf.Max(0.01f, earningsFadeDuration));
        if (earningsVisible)
        {
            float easedProgress = Mathf.SmoothStep(0f, 1f, fadeProgress);
            SetEarningsOpacity(1f - easedProgress);
            SetEarningsOffset(earningsRiseDistance * easedProgress);
        }

        if (fadeProgress >= 1f)
            HideEarnings();

        float balanceFadeProgress = Mathf.Clamp01(
            (earningsElapsed - earningsHoldDuration - balanceExtraDuration) /
            Mathf.Max(0.01f, earningsFadeDuration));
        if (balanceVisible)
            SetBalanceOpacity(1f - Mathf.SmoothStep(0f, 1f, balanceFadeProgress));
        if (balanceFadeProgress >= 1f)
            HideBalance();
    }

    private void HandleWalletChanged()
    {
        int sessionEarned = Wallet.SessionEarned;
        UpdateText();

        if (sessionEarned > previousSessionEarned)
        {
            earningsElapsed = 0f;
            earningsVisible = true;
            balanceVisible = true;
            SetEarningsOffset(0f);
            SetEarningsOpacity(1f);
            SetBalanceOpacity(1f);
        }
        else if (sessionEarned <= 0)
        {
            // Сброс попытки или зачисление: никаких устаревших +N после победы.
            HideEarnings();
        }

        previousSessionEarned = sessionEarned;
    }

    private void UpdateText()
    {
        if (currentBalanceText != null)
        {
            currentBalanceText.text = $"{(long)Wallet.Balance + Wallet.SessionEarned} M";
        }

        if (runEarningsText != null)
            runEarningsText.text = $"{Wallet.SessionEarned} M";
    }

    private void HideEarnings()
    {
        earningsVisible = false;
        SetEarningsOpacity(0f);
        SetEarningsOffset(0f);
    }

    private void SetEarningsOffset(float offset)
    {
        // LayoutGroup управляет RectTransform. Сдвигаем только текст через поля TMP,
        // сохраняя их сумму и размер слота, чтобы соседние элементы не двигались.
        SetTextOffset(runEarningsText, runEarningsMargin, offset);
        SetTextOffset(plusSignText, plusSignMargin, offset);
    }

    private static void SetTextOffset(TMP_Text text, Vector4 initialMargin, float offset)
    {
        if (text == null) return;
        initialMargin.y -= offset;
        initialMargin.w += offset;
        text.margin = initialMargin;
    }

    private void HideBalance()
    {
        balanceVisible = false;
        SetBalanceOpacity(0f);
    }

    private void SetBalanceOpacity(float alpha)
    {
        if (currentBalanceText != null)
            currentBalanceText.color = new Color(1f, 1f, 1f, alpha);
        if (coinIcon != null)
            coinIcon.color = new Color(1f, 1f, 1f, alpha);
    }

    private void SetEarningsOpacity(float alpha)
    {
        // Прозрачность вместо SetActive сохраняет раскладку CurrencyPanel без скачков.
        Color color = new Color(1f, 1f, 1f, alpha);
        if (plusSignText != null)
            plusSignText.color = color;
        if (runEarningsText != null)
            runEarningsText.color = color;
    }
}
