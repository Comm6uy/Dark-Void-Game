using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LootChest : MonoBehaviour, IInteractable
{
    [Header("Подсказка")]
    [SerializeField] private string hintText = "[E] Открыть";

    [Header("Монеты")]
    [SerializeField] private int minCoins = 15;
    [SerializeField] private int maxCoins = 50;

    [Header("Визуал открытия")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite openedSprite;
    [SerializeField] private Color openedTint = new Color(0.55f, 0.55f, 0.55f, 1f);

    // Бустеры больше не выпадают из сундуков — покупаются только в магазине.
    private bool containsKey;
    private bool isOpened;

    public bool ContainsKey => containsKey;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetContainsKey(bool hasKey)
    {
        containsKey = hasKey;
    }

    // --- IInteractable ---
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
            GiveKey();
        else
            GiveCoins();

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

    private void GiveCoins()
    {
        int baseCoins = Random.Range(minCoins, maxCoins + 1);

        if (GameManager.Instance != null)
            GameManager.Instance.AddCoins(baseCoins);
        else
            GameEvents.CoinsCollected(baseCoins);

        Debug.Log($"[LootChest] Выпало монет: {baseCoins}");
    }
}
