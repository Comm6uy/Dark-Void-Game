using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelKeyUI : MonoBehaviour
{
    [Header("Ссылки UI")]
    [SerializeField] private Image keyIcon;
    [Tooltip("Опционально: текстовая подпись рядом с иконкой")]
    [SerializeField] private TMP_Text statusText;

    [Header("Внешний вид")]
    [Tooltip("Если включено — иконка полностью скрыта до подбора ключа")]
    [SerializeField] private bool hideUntilCollected = false;
    [SerializeField] private Color missingColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color collectedColor = new Color(1f, 0.88f, 0.25f, 1f);

    [Header("Тексты (если указан Status Text)")]
    [SerializeField] private string missingText = "Ключ: 0/1";
    [SerializeField] private string collectedText = "Ключ: 1/1";

    [Header("Анимация подбора")]
    [SerializeField] private float punchDuration = 0.6f;
    [SerializeField] private float punchScale = 1.35f;

    private float punchTimer = 0f;
    private Vector3 defaultScale = Vector3.one;

    void Awake()
    {
        if (keyIcon == null)
            keyIcon = GetComponent<Image>();

        if (keyIcon != null)
            defaultScale = keyIcon.rectTransform.localScale;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnKeyCollected += HandleKeyCollected;
            GameManager.Instance.OnKeyConsumed += HandleKeyConsumed;
            ApplyState(GameManager.Instance.HasLevelKey, animate: false);
        }
        else
        {
            ApplyState(false, animate: false);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnKeyCollected -= HandleKeyCollected;
            GameManager.Instance.OnKeyConsumed -= HandleKeyConsumed;
    }

    void Update()
    {
        if (punchTimer <= 0f || keyIcon == null) return;

        punchTimer -= Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(punchTimer / punchDuration);
        keyIcon.rectTransform.localScale = Vector3.Lerp(defaultScale, defaultScale * punchScale, t);

        if (punchTimer <= 0f)
            keyIcon.rectTransform.localScale = defaultScale;
    }

    private void HandleKeyCollected()
    {
        ApplyState(true, animate: true);
    }

    private void HandleKeyConsumed()
    {
        ApplyState(false, animate: false);
    }

    private void ApplyState(bool hasKey, bool animate)
    {
        if (keyIcon != null)
        {
            keyIcon.enabled = hasKey || !hideUntilCollected;
            keyIcon.color = hasKey ? collectedColor : missingColor;
        }

        if (statusText != null)
        {
            statusText.gameObject.SetActive(hasKey || !hideUntilCollected);
            statusText.text = hasKey ? collectedText : missingText;
            statusText.color = hasKey ? collectedColor : missingColor;
        }

        if (animate && hasKey)
            punchTimer = punchDuration;
    }
}