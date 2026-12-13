using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LootChest : MonoBehaviour, IInteractable
{
    [Header("Подсказка")]
    [SerializeField] private string hintText = "[E] Открыть";

    [Header("Монеты")]
    [SerializeField] private int minCoins = 25;
    [SerializeField] private int maxCoins = 50;

    [Header("Визуал открытия")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite openedSprite;
    [SerializeField] private Color openedTint = new Color(0.55f, 0.55f, 0.55f, 1f);

    protected bool isOpened;

    public bool IsOpened => isOpened;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // --- IInteractable ---
    public virtual string GetHintText() => hintText;
    public virtual bool CanInteract() => !isOpened;

    public virtual void Interact(GameObject interactor)
    {
        if (isOpened) return;
        OpenChest();
    }

    protected virtual void OpenChest()
    {
        isOpened = true;
        GiveCoins();

        if (spriteRenderer != null)
        {
            if (openedSprite != null)
                spriteRenderer.sprite = openedSprite;
            else
                spriteRenderer.color = openedTint;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
    }

    protected virtual void GiveCoins()
    {
        int baseCoins = Random.Range(minCoins, maxCoins + 1);

        if (GameManager.Instance != null)
            GameManager.Instance.AddCoins(baseCoins);
        else
            GameEvents.CoinsCollected(baseCoins);

        Debug.Log($"[LootChest] Выпало монет: {baseCoins}");
    }
}
