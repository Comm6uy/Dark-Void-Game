using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

/// <summary>
/// Магазин бустеров без UI: покупка за внутриигровую валюту и выдача
/// купленных бустеров на старте каждой игровой сессии (уровня).
/// Кнопки будущего ShopPanel просто вызывают TryBuy().
/// </summary>
public static class BoosterShop
{
    public static event Action Changed;

    private static List<BaseBooster> cachedCatalog;
    private static Dictionary<string, BaseBooster> catalogById;

    public static IReadOnlyList<BaseBooster> Catalog => GetCatalog();

    public static int GetRemainingSessions(string boosterId)
    {
        List<string> ids = Ids;
        List<int> sessions = Sessions;
        if (ids == null || sessions == null || string.IsNullOrWhiteSpace(boosterId)) return 0;

        SyncLists();
        int index = ids.IndexOf(boosterId);
        return index >= 0 && index < sessions.Count ? sessions[index] : 0;
    }

    public static bool IsOwned(string boosterId) => GetRemainingSessions(boosterId) > 0;

    public static bool TryBuy(BaseBooster booster)
    {
        if (booster == null || string.IsNullOrWhiteSpace(booster.boosterId))
        {
            Debug.LogWarning("[BoosterShop] Нельзя купить бустер без boosterId.");
            return false;
        }

        if (!Wallet.TrySpend(booster.price))
        {
            Debug.Log($"[BoosterShop] Не хватает монет на '{booster.boosterName}' (нужно {booster.price}, есть {Wallet.Balance}).");
            return false;
        }

        List<string> ids = Ids;
        List<int> sessions = Sessions;
        SyncLists();

        int index = ids.IndexOf(booster.boosterId);
        if (index < 0)
        {
            ids.Add(booster.boosterId);
            sessions.Add(booster.sessions);
        }
        else
        {
            sessions[index] += booster.sessions;
        }

        YG2.SaveProgress();
        Changed?.Invoke();
        Debug.Log($"[BoosterShop] Куплен '{booster.boosterName}' на {booster.sessions} сессий. Осталось: {GetRemainingSessions(booster.boosterId)}");
        return true;
    }

    /// <summary>Списать по одной сессии каждого купленного бустера и активировать их.</summary>
    public static void ActivatePurchasedForLevel()
    {
        List<string> ids = Ids;
        List<int> sessions = Sessions;
        if (ids == null || sessions == null) return;

        SyncLists();
        bool changed = false;

        for (int i = 0; i < ids.Count && i < sessions.Count; i++)
        {
            if (sessions[i] <= 0) continue;

            BaseBooster booster = FindById(ids[i]);
            if (booster == null)
            {
                Debug.LogWarning($"[BoosterShop] Купленный бустер '{ids[i]}' не найден в Resources/Boosters.");
                continue;
            }

            sessions[i]--;
            changed = true;
            booster.Activate();
            Debug.Log($"[BoosterShop] Активирован '{booster.boosterName}'. Осталось сессий: {sessions[i]}");
        }

        if (changed)
        {
            YG2.SaveProgress();
            Changed?.Invoke();
        }
    }

    public static void ResetOwned()
    {
        if (YG2.saves == null) return;
        YG2.saves.ownedBoosterIds = new List<string>();
        YG2.saves.ownedBoosterSessions = new List<int>();
        YG2.SaveProgress();
        Changed?.Invoke();
    }

    private static BaseBooster FindById(string id)
    {
        GetCatalog();
        return catalogById != null && catalogById.TryGetValue(id, out BaseBooster booster) ? booster : null;
    }

    private static IReadOnlyList<BaseBooster> GetCatalog()
    {
        if (cachedCatalog == null)
        {
            BaseBooster[] found = Resources.LoadAll<BaseBooster>("Boosters");
            cachedCatalog = new List<BaseBooster>(found);
            catalogById = new Dictionary<string, BaseBooster>();

            foreach (BaseBooster booster in found)
            {
                if (booster == null || string.IsNullOrWhiteSpace(booster.boosterId)) continue;
                catalogById[booster.boosterId] = booster;
            }
        }

        return cachedCatalog;
    }

    private static List<string> Ids
    {
        get
        {
            if (YG2.saves == null) return null;
            if (YG2.saves.ownedBoosterIds == null)
                YG2.saves.ownedBoosterIds = new List<string>();
            return YG2.saves.ownedBoosterIds;
        }
    }

    private static List<int> Sessions
    {
        get
        {
            if (YG2.saves == null) return null;
            if (YG2.saves.ownedBoosterSessions == null)
                YG2.saves.ownedBoosterSessions = new List<int>();
            return YG2.saves.ownedBoosterSessions;
        }
    }

    private static void SyncLists()
    {
        List<string> ids = Ids;
        List<int> sessions = Sessions;
        if (ids == null || sessions == null) return;

        while (sessions.Count < ids.Count) sessions.Add(0);
        while (sessions.Count > ids.Count) sessions.RemoveAt(sessions.Count - 1);
    }
}
