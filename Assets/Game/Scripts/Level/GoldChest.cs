using System;
using UnityEngine;

/// <summary>
/// Редкий сундук: вместо обычных монет даёт 150-300, открывается золотым ключом.
/// Общая логика открытия и визуала унаследована от LootChest.
/// </summary>
public class GoldChest : LootChest
{
    [Header("Золотой сундук")]
    [SerializeField] private string lockedHintText = "Заперто. Нужен золотой ключ";
    [SerializeField] private string readyHintText = "[E] Открыть золотой сундук";
    [SerializeField] private int goldenMinCoins = 150;
    [SerializeField] private int goldenMaxCoins = 300;

    public event Action OnLockedInteract;

    public override string GetHintText()
    {
        if (IsOpened) return string.Empty;

        bool hasKey = GameManager.Instance != null && GameManager.Instance.GoldenKeys > 0;
        return hasKey ? readyHintText : lockedHintText;
    }

    public override void Interact(GameObject interactor)
    {
        if (IsOpened) return;

        if (GameManager.Instance == null || !GameManager.Instance.TrySpendGoldenKey())
        {
            OnLockedInteract?.Invoke();
            Debug.Log("[GoldChest] Дверь заперта — нужен золотой ключ.");
            return;
        }

        OpenChest();
    }

    protected override void GiveCoins()
    {
        int baseCoins = Random.Range(goldenMinCoins, goldenMaxCoins + 1);

        if (GameManager.Instance != null)
            GameManager.Instance.AddCoins(baseCoins);
        else
            GameEvents.CoinsCollected(baseCoins);

        Debug.Log($"[GoldChest] Выпало золотых монет: {baseCoins}");
    }
}
