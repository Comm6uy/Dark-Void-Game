using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Спавнер сундуков. Сундуки появляются только в комнатах (по RoomId зон).
/// Ключ больше не прячется в сундуке — у него свой KeySpawner.
/// </summary>
public class ChestSpawner : MonoBehaviour, IItemSpawn
{
    [Header("Префабы сундуков")]
    [SerializeField] private LootChest chestPrefab;

    [Tooltip("Шанс появиться ЗАМЕСТО обычного сундука")]
    [Range(0f, 1f)]
    [SerializeField] private float goldChestChance = 0.1f;

    [SerializeField] private GoldChest goldChestPrefab;

    [Header("Баланс спавна")]
    [Tooltip("Минимальное число сундуков на уровне")]
    [SerializeField] private int minChestsPerLevel = 2;

    [Tooltip("Максимальное число сундуков (0 = без ограничения)")]
    [SerializeField] private int maxChestsPerLevel = 0;

    private readonly List<LootChest> spawnedChests = new List<LootChest>();

    public IReadOnlyList<LootChest> SpawnedChests => spawnedChests;

    public void Spawn()
    {
        if (chestPrefab == null)
        {
            Debug.LogWarning("[ChestSpawner] Не назначен Chest Prefab!");
            return;
        }

        ChestSpawnPoint[] allPoints = FindObjectsByType<ChestSpawnPoint>(FindObjectsSortMode.None);
        if (allPoints.Length == 0)
        {
            Debug.LogWarning("[ChestSpawner] На сцене нет ни одного ChestSpawnPoint!");
            return;
        }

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

        List<ChestSpawnPoint> selected = new List<ChestSpawnPoint>();
        List<ChestSpawnPoint> skipped = new List<ChestSpawnPoint>();

        foreach (var kvp in rooms)
        {
            List<ChestSpawnPoint> roomPoints = kvp.Value;
            ChestSpawnPoint chosen = roomPoints[Random.Range(0, roomPoints.Count)];

            if (Random.value <= chosen.SpawnChance)
                selected.Add(chosen);
            else
                skipped.Add(chosen);
        }

        while (selected.Count < minChestsPerLevel && skipped.Count > 0)
        {
            int idx = Random.Range(0, skipped.Count);
            selected.Add(skipped[idx]);
            skipped.RemoveAt(idx);
        }

        if (maxChestsPerLevel > 0)
        {
            int cap = Mathf.Max(minChestsPerLevel, maxChestsPerLevel);
            while (selected.Count > cap)
                selected.RemoveAt(Random.Range(0, selected.Count));
        }

        spawnedChests.Clear();
        int goldenCount = 0;
        foreach (var point in selected)
        {
            bool spawnGold = goldChestPrefab != null && Random.value <= goldChestChance;
            LootChest prefab = spawnGold ? goldChestPrefab : chestPrefab;
            LootChest chest = Instantiate(prefab, point.transform.position, Quaternion.identity);
            spawnedChests.Add(chest);
            if (spawnGold) goldenCount++;
        }

        Debug.Log($"[ChestSpawner] Заспавнено сундуков: {spawnedChests.Count} (золотых: {goldenCount}).");
    }
}
