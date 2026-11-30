using TMPro;
using UnityEngine;

public class LevelCoinsUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private TMP_Text coinsText;
    [Tooltip("Опционально: отдельный текст рядом для всплывающего +25")]
    [SerializeField] private TMP_Text addedPopupText;

    [Header("Настройки отображения")]
    [SerializeField] private string prefix = ""; // Например, "Монеты: " или оставьте пустым, если рядом иконка
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color popupColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private float popupDuration = 1.2f;
    [SerializeField] private float punchScale = 1.15f;

    public int SessionCoins { get; private set; } = 0;

    private float popupTimer = 0f;
    private Vector3 defaultScale = Vector3.one;

    void Awake()
    {
        if (coinsText == null)
            coinsText = GetComponent<TMP_Text>();

        if (coinsText != null)
            defaultScale = coinsText.rectTransform.localScale;

        if (addedPopupText != null)
            addedPopupText.gameObject.SetActive(false);

        UpdateText();
    }

    void OnEnable()
    {
        GameEvents.OnCoinsCollected += HandleCoinsCollected;
    }

    void OnDisable()
    {
        GameEvents.OnCoinsCollected -= HandleCoinsCollected;
    }

    void Update()
    {
        if (coinsText == null) return;

        if (popupTimer > 0f)
        {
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
    }

    private void HandleCoinsCollected(int amount)
    {
        if (amount <= 0) return;

        SessionCoins += amount;
        UpdateText();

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
        if (coinsText != null)
            coinsText.text = $"{prefix}{SessionCoins}";
    }
}