using UnityEngine;
using UnityEngine.UI;

/// <summary>Отображает постоянный счёт игрока (используется в Menu и Game).</summary>
public class CurrencyUI : MonoBehaviour
{
    [Header("Тексты")]
    [SerializeField] private Text coinsText;
    [SerializeField] private Text crystalsText;
    [SerializeField] private string coinsPrefix = "Монеты: ";
    [SerializeField] private string crystalsPrefix = "Кристаллы: ";

    private void OnEnable()
    {
        Wallet.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Wallet.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (coinsText != null)
            coinsText.text = $"{coinsPrefix}{Wallet.Balance}";

        if (crystalsText != null)
            crystalsText.text = $"{crystalsPrefix}{(YG.YG2.saves != null ? YG.YG2.saves.crystalsCollected : 0)}";
    }
}
