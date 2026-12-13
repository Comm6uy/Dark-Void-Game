using System.Collections.Generic;
using UnityEngine;

/// <summary>Спавнер записок: по одной случайной точке на комнату.</summary>
public class NoteSpawner : MonoBehaviour, IItemSpawn
{
    [SerializeField] private NoteInteractable notePrefab;

    public void Spawn()
    {
        if (notePrefab == null)
        {
            Debug.LogWarning("[NoteSpawner] Не назначен Note Prefab!");
            return;
        }

        NoteSpawnZone[] allPoints = FindObjectsByType<NoteSpawnZone>(FindObjectsSortMode.None);
        if (allPoints.Length == 0)
        {
            Debug.LogWarning("[NoteSpawner] На сцене нет ни одного NoteSpawnZone!");
            return;
        }

        Dictionary<string, List<NoteSpawnZone>> rooms = new Dictionary<string, List<NoteSpawnZone>>();
        foreach (var point in allPoints)
        {
            if (!rooms.TryGetValue(point.RoomId, out var list))
            {
                list = new List<NoteSpawnZone>();
                rooms[point.RoomId] = list;
            }
            list.Add(point);
        }

        int spawned = 0;
        foreach (var kvp in rooms)
        {
            List<NoteSpawnZone> roomPoints = kvp.Value;
            NoteSpawnZone chosen = roomPoints[Random.Range(0, roomPoints.Count)];
            if (Random.value > chosen.SpawnChance) continue;

            Instantiate(notePrefab, chosen.transform.position, Quaternion.identity);
            spawned++;
        }

        Debug.Log($"[NoteSpawner] Заспавнено записок: {spawned}.");
    }
}
