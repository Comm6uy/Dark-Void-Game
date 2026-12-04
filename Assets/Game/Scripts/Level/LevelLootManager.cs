using System.Collections.Generic;
using UnityEngine;

public class LevelLootManager : MonoBehaviour
{
    [Header("Префаб сундука")]
    [SerializeField] private LootChest chestPrefab;

    [Header("Баланс спавна")]
    [Tooltip("Минимальное число сундуков на уровне (минимум 1, чтобы ключ точно появился)")]
    [SerializeField] private int minChestsPerLevel = 2;

    [Tooltip("Максимальное число сундуков (0 = без ограничения)")]
    [SerializeField] private int maxChestsPerLevel = 0;

    [Tooltip("Гарантированно положить ключ от выхода в один случайный сундук")]
    [SerializeField] private bool guaranteeKeyInOneChest = true;

    private readonly List<LootChest> spawnedChests = new List<LootChest>();

    void Start()
    {
        SpawnChestsAndAssignKey();
    }

    private void SpawnChestsAndAssignKey()
    {
        if (chestPrefab == null)
        {
            Debug.LogWarning("[LevelLootManager] Не назначен Chest Prefab!");
            return;
        }

        ChestSpawnPoint[] allPoints = FindObjectsByType<ChestSpawnPoint>(FindObjectsSortMode.None);
        if (allPoints.Length == 0)
        {
            Debug.LogWarning("[LevelLootManager] На сцене нет ни одного ChestSpawnPoint!");
            return;
        }

        // 1. Группируем точки по комнатам (по RoomId)
        Dictionary<string, List<ChestSpawnPoint>> rooms = new Dictionary<string, List<ChestSpawnPoint>>();
        foreach (var point in allPoints)
        {
            if (!rooms.TryGetValue(point.RoomId, out var list))
            {
                list = new List<ChestSpawnPoint>();
                rooms[point.RoomId] = list;
            }
            list.Add(point);
        }

        // 2. Из каждой комнаты выбираем 1 случайную точку и кидаем шанс спавна
        List<ChestSpawnPoint> selectedPoints = new List<ChestSpawnPoint>();
        List<ChestSpawnPoint> skippedPoints = new List<ChestSpawnPoint>();

        foreach (var kvp in rooms)
        {
            List<ChestSpawnPoint> roomPoints = kvp.Value;
            ChestSpawnPoint chosen = roomPoints[Random.Range(0, roomPoints.Count)];

            if (Random.value <= chosen.SpawnChance)
                selectedPoints.Add(chosen);
            else
                skippedPoints.Add(chosen);
        }

        // 3. Гарантируем минимальное число сундуков (для ключа нужен хотя бы 1)
        int requiredMin = guaranteeKeyInOneChest ? Mathf.Max(1, minChestsPerLevel) : minChestsPerLevel;
        while (selectedPoints.Count < requiredMin && skippedPoints.Count > 0)
        {
            int idx = Random.Range(0, skippedPoints.Count);
            selectedPoints.Add(skippedPoints[idx]);
            skippedPoints.RemoveAt(idx);
        }

        // 4. Если задан максимум — убираем лишние случайно
        if (maxChestsPerLevel > 0)
        {
            int cap = Mathf.Max(requiredMin, maxChestsPerLevel);
            while (selectedPoints.Count > cap)
            {
                selectedPoints.RemoveAt(Random.Range(0, selectedPoints.Count));
            }
        }

        // 5. Спавним сундуки
        spawnedChests.Clear();
        foreach (var point in selectedPoints)
        {
            LootChest chest = Instantiate(chestPrefab, point.transform.position, Quaternion.identity);
            spawnedChests.Add(chest);
        }

        // 6. Кладём ключ ровно в один случайный сундук
        if (guaranteeKeyInOneChest && spawnedChests.Count > 0)
        {
            int keyIndex = Random.Range(0, spawnedChests.Count);
            spawnedChests[keyIndex].SetContainsKey(true);
            Debug.Log($"[LevelLootManager] Заспавнено сундуков: {spawnedChests.Count}. Ключ спрятан в сундуке #{keyIndex + 1}.");
        }

        // Сундуки появились после первой печки — перепекаем навимеш,
        // чтобы они стали препятствиями для врагов.
        FindAnyObjectByType<NavMeshBootstrap>()?.Rebuild();
    }
}