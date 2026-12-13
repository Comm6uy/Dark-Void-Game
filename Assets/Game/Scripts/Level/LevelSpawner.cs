using UnityEngine;

/// <summary>
/// Запускает все IItemSpawn на старте уровня, затем перепекает навимеш
/// под заспавненные сундуки. Выполняется после NavMeshBootstrap (-100).
/// </summary>
[DefaultExecutionOrder(-50)]
public class LevelSpawner : MonoBehaviour
{
    [SerializeField] private bool rebuildNavMeshAfterSpawn = true;

    private void Start()
    {
        MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (MonoBehaviour behaviour in all)
        {
            if (behaviour is IItemSpawn spawner)
                spawner.Spawn();
        }

        if (rebuildNavMeshAfterSpawn)
            FindAnyObjectByType<NavMeshBootstrap>()?.Rebuild();
    }
}
