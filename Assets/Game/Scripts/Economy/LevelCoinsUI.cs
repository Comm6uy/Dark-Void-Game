using TMPro;
using UnityEngine;

/// <summary>
/// Показывает постоянный баланс и заработок текущего захода в отдельных полях.
/// Зачислением монет управляют Wallet и GameManager, а не UI.
/// </summary>
public class LevelCoinsUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private TMP_Text currentBalanceText;
    [SerializeField] private TMP_Text runEarningsText;
    [Tooltip("Опционально: отдельный текст рядом для всплывающего +25")]
    [SerializeField] private TMP_Text addedPopupText;

    [Header("Настройки отображения")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color popupColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private float popupDuration = 1.2f;
    [SerializeField] private float punchScale = 1.15f;

    public int SessionCoins => Wallet.SessionEarned;

    private float popupTimer;
    private Vector3 defaultScale = Vector3.one;

    private void Awake()
    {
        if (runEarningsText != null)
            defaultScale = runEarningsText.rectTransform.localScale;

        if (addedPopupText != null)
            addedPopupText.gameObject.SetActive(false);

        UpdateText();
    }

    private void OnEnable()
    {
        Wallet.Changed += HandleWalletChanged;
        GameEvents.OnCoinsCollected += ShowPopup;
        UpdateText();
    }

    private void OnDisable()
    {
        Wallet.Changed -= HandleWalletChanged;
        GameEvents.OnCoinsCollected -= ShowPopup;
    }

    private void Update()
    {
        if (runEarningsText == null || popupTimer <= 0f) return;

        popupTimer -= Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(popupTimer / popupDuration);
        runEarningsText.rectTransform.localScale = Vector3.Lerp(defaultScale, defaultScale * punchScale, t);

        if (popupTimer <= 0f)
        {
            runEarningsText.rectTransform.localScale = defaultScale;
            runEarningsText.color = normalColor;

            if (addedPopupText != null)
                addedPopupText.gameObject.SetActive(false);
        }
    }

    private void HandleWalletChanged()
    {
        UpdateText();
    }

    private void ShowPopup(int amount)
    {
        if (amount <= 0) return;

        popupTimer = popupDuration;
        if (runEarningsText != null)
            runEarningsText.color = popupColor;

        if (addedPopupText != null)
        {
            addedPopupText.text = $"+{amount}";
            addedPopupText.color = popupColor;
            addedPopupText.gameObject.SetActive(true);
        }
    }

    private void UpdateText()
    {
        if (currentBalanceText != null)
            currentBalanceText.text = $"{Wallet.Balance} M";

        if (runEarningsText != null)
            runEarningsText.text = $"{Wallet.SessionEarned} M";
    }
}
