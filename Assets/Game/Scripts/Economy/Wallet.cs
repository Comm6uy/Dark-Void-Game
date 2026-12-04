using System;
using UnityEngine;
using YG;

/// <summary>
/// Кошелёк: постоянный баланс хранится в YG2.saves, монеты за уровень
/// считаются отдельно и зачисляются на баланс только в конце уровня.
/// </summary>
public static class Wallet
{
    public static event Action Changed;

    /// <summary>Монеты, заработанные в текущем прохождении уровня.</summary>
    public static int SessionEarned { get; private set; }

    /// <summary>Постоянный счёт игрока.</summary>
    public static int Balance => YG2.saves != null ? YG2.saves.coinsCollected : 0;

    public static void AddToSession(int amount)
    {
        if (amount <= 0) return;
        SessionEarned += amount;
        Changed?.Invoke();
    }

    public static void AddToBalance(int amount)
    {
        if (amount <= 0 || YG2.saves == null) return;
        YG2.saves.coinsCollected += amount;
        Changed?.Invoke();
    }

    public static bool TrySpend(int amount)
    {
        if (amount <= 0 || YG2.saves == null || YG2.saves.coinsCollected < amount)
            return false;

        YG2.saves.coinsCollected -= amount;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Зачислить заработанное за уровень на постоянный счёт.</summary>
    public static int BankSession()
    {
        int amount = SessionEarned;
        if (amount <= 0) return 0;

        if (YG2.saves != null)
        {
            YG2.saves.coinsCollected += amount;
            YG2.SaveProgress();
        }

        SessionEarned = 0;
        Changed?.Invoke();
        Debug.Log($"[Wallet] Зачислено на счёт: {amount} монет. Баланс: {Balance}");
        return amount;
    }

    public static void ResetSession()
    {
        if (SessionEarned == 0) return;
        SessionEarned = 0;
        Changed?.Invoke();
    }
}
