using TMPro;
using UnityEngine;

/// <summary>
/// Показывает монеты, заработанные за текущий уровень (0 на старте),
/// и постоянный счёт игрока. Баланс зачисляется в Wallet.BankSession()
/// на победе/смерти.
/// </summary>
public class LevelCoinsUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private TMP_Text coinsText;
    [Tooltip("Опционально: отдельный текст рядом для всплывающего +25")]
    [SerializeField] private TMP_Text addedPopupText;

    [Header("Настройки отображения")]
    [SerializeField] private string prefix = ""; // Например, "Монеты: "
    [SerializeField] private bool showBalance = true;
    [SerializeField] private string balancePrefix = " | Баланс: ";
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color popupColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private float popupDuration = 1.2f;
    [SerializeField] private float punchScale = 1.15f;

    public int SessionCoins => Wallet.SessionEarned;

    private float popupTimer;
    private Vector3 defaultScale = Vector3.one;

    private void Awake()
    {
        if (coinsText == null)
            coinsText = GetComponent<TMP_Text>();

        if (coinsText != null)
            defaultScale = coinsText.rectTransform.localScale;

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
        if (coinsText == null || popupTimer <= 0f) return;

        popupTimer -= Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(popupTimer / popupDuration);
        coinsText.rectTransform.localScale = Vector3.Lerp(defaultScale, defaultScale * punchScale, t);

        if (popupTimer <= 0f)
        {
            coinsText.rectTransform.localScale = defaultScale;
            coinsText.color = normalColor;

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
        if (coinsText != null)
            coinsText.color = popupColor;

        if (addedPopupText != null)
        {
            addedPopupText.text = $"+{amount}";
            addedPopupText.color = popupColor;
            addedPopupText.gameObject.SetActive(true);
        }
    }

    private void UpdateText()
    {
        if (coinsText == null) return;

        string text = $"{prefix}{Wallet.SessionEarned}";
        if (showBalance)
            text += $"{balancePrefix}{Wallet.Balance}";

        coinsText.text = text;
    }
}
