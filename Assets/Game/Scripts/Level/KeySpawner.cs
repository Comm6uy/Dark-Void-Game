using UnityEngine;

/// <summary>Спавнит ровно один ключ от выхода в случайной зоне локации.</summary>
public class KeySpawner : MonoBehaviour, IItemSpawn
{
    [SerializeField] private LevelKey keyPrefab;

    public void Spawn()
    {
        if (keyPrefab == null)
        {
            Debug.LogWarning("[KeySpawner] Не назначен Key Prefab!");
            return;
        }

        KeySpawnZone[] zones = FindObjectsByType<KeySpawnZone>(FindObjectsSortMode.None);
        if (zones.Length == 0)
        {
            Debug.LogWarning("[KeySpawner] На сцене нет ни одного KeySpawnZone — ключ не появился!");
            return;
        }

        KeySpawnZone zone = zones[Random.Range(0, zones.Length)];
        Instantiate(keyPrefab, zone.transform.position, Quaternion.identity);
        Debug.Log($"[KeySpawner] Ключ заспавнен в зоне {zone.name}.");
    }
}
