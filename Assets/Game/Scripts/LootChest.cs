using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LootChest : MonoBehaviour, IInteractable
{
    [Header("Подсказка")]
    [SerializeField] private string hintText = "[E] Открыть";

    [Header("Бустеры (ScriptableObject)")]
    [SerializeField] private BaseBooster energyBooster;
    [SerializeField] private BaseBooster timeBooster;

    [Header("Шансы обычного лута (в сумме желательно 100)")]
    [Range(0, 100)] [SerializeField] private int coinsWeight = 50;
    [Range(0, 100)] [SerializeField] private int energyBoosterWeight = 25;
    [Range(0, 100)] [SerializeField] private int timeBoosterWeight = 25;

    [Header("Монеты")]
    [SerializeField] private int minCoins = 15;
    [SerializeField] private int maxCoins = 50;

    [Header("Визуал открытия")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite openedSprite;
    [SerializeField] private Color openedTint = new Color(0.55f, 0.55f, 0.55f, 1f);

    private bool containsKey = false;
    private bool isOpened = false;

    public bool ContainsKey => containsKey;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetContainsKey(bool hasKey)
    {
        containsKey = hasKey;
    }

    // --- Реализация IInteractable ---
    public string GetHintText() => hintText;
    public bool CanInteract() => !isOpened;

    public void Interact(GameObject interactor)
    {
        if (isOpened) return;
        OpenChest();
    }

    private void OpenChest()
    {
        isOpened = true;

        if (containsKey)
        {
            GiveKey();
        }
        else
        {
            GiveRandomLoot();
        }

        if (spriteRenderer != null)
        {
            if (openedSprite != null)
                spriteRenderer.sprite = openedSprite;
            else
                spriteRenderer.color = openedTint;
        }

        GetComponent<Collider2D>().enabled = false;
    }

    private void GiveKey()
    {
        GameManager.Instance?.CollectKey();
        Debug.Log("[LootChest] Из сундука выпал КЛЮЧ от выхода!");
    }

    private void GiveRandomLoot()
    {
        bool canDropTime = timeBooster != null
            && (GameManager.Instance == null || !GameManager.Instance.IsLastHopeActive);
        bool canDropEnergy = energyBooster != null
            && (GameManager.Instance == null || !GameManager.Instance.IsLastHopeActive);

        int wCoins = Mathf.Max(0, coinsWeight);
        int wEnergy = canDropEnergy ? Mathf.Max(0, energyBoosterWeight) : 0;
        int wTime = canDropTime ? Mathf.Max(0, timeBoosterWeight) : 0;

        int totalWeight = wCoins + wEnergy + wTime;
        if (totalWeight <= 0)
        {
            GiveCoins();
            return;
        }

        int roll = Random.Range(0, totalWeight);

        if (roll < wCoins)
        {
            GiveCoins();
        }
        else if (roll < wCoins + wEnergy)
        {
            energyBooster.Activate();
            Debug.Log("[LootChest] Активирован бустер: Безлимитная энергия!");
        }
        else
        {
            timeBooster.Activate();
            Debug.Log("[LootChest] Активирован бустер: Увеличение времени!");
        }
    }

    private void GiveCoins()
    {
        int baseCoins = Random.Range(minCoins, maxCoins + 1);

        if (GameManager.Instance != null)
            GameManager.Instance.AddCoins(baseCoins);
        else
            GameEvents.CoinsCollected(baseCoins);

        Debug.Log($"[LootChest] Выпало {baseCoins} (базовых) монет!");
    }
}