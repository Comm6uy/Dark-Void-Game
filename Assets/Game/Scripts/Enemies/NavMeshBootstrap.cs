using UnityEngine;
using UnityEngine.AI;
using NavMeshPlus.Components;

/// <summary>
/// Печёт 2D-навимеш при старте уровня и привязывает агентов к свежему навимешу.
/// Без этого агенты остаются вне навимеша и идут напрямую сквозь стены.
/// </summary>
[DefaultExecutionOrder(-100)]
public class NavMeshBootstrap : MonoBehaviour
{
    [SerializeField] private NavMeshSurface surface;
    [Tooltip("Перепекать навимеш при каждом старте уровня")]
    [SerializeField] private bool rebuildOnStart = true;

    [Header("Зона печки")]
    [Tooltip("Размер зоны в локальных осях поверхности (повёрнута на -90° по X)")]
    [SerializeField] private Vector3 volumeSize = new Vector3(140f, 6f, 100f);
    [SerializeField] private Vector3 volumeCenter = Vector3.zero;

    private void Awake()
    {
        if (surface == null)
            surface = FindAnyObjectByType<NavMeshSurface>();

        if (surface == null)
        {
            Debug.LogWarning("[NavMeshBootstrap] На сцене нет NavMeshSurface — враги не смогут обходить стены.");
            return;
        }

        // Явно задаём большую зону: стандартные 10x10 не накрывают весь уровень.
        surface.collectObjects = CollectObjects.Volume;
        surface.center = volumeCenter;
        surface.size = volumeSize;
    }

    // Объекты сцены (тайлмапы, модификаторы) ещё не готовы в Awake — печём в Start.
    private void Start()
    {
        if (rebuildOnStart) Rebuild();
    }

    /// <summary>Перепечь навимеш и заново привязать всех агентов.</summary>
    public void Rebuild()
    {
        if (surface == null) return;

        // Временно выключаем агентов, иначе Unity ругается
        // "Failed to create agent because there is no valid NavMesh" при AddNavMeshData.
        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);

        foreach (NavMeshAgent agent in agents)
        {
            if (agent == null) continue;

            BaseEnemy enemy = agent.GetComponent<BaseEnemy>();
            // Мёртвых и Руку (ей навигатор не нужен) не трогаем.
            if ((enemy != null && enemy.IsDead) || agent.GetComponent<HandEnemy>() != null) continue;

            if (agent.enabled) agent.enabled = false;
        }

        surface.BuildNavMesh();

        foreach (NavMeshAgent agent in agents)
        {
            if (agent == null || agent.GetComponent<HandEnemy>() != null) continue;
            BaseEnemy enemy = agent.GetComponent<BaseEnemy>();
            if (enemy != null && enemy.IsDead) continue;
            if (!agent.enabled) agent.enabled = true;
        }

        BindAgents(agents);
        Debug.Log("[NavMeshBootstrap] 2D-навимеш перепечён, агенты привязаны.");
    }

    private static void BindAgents(NavMeshAgent[] agents)
    {
        int bound = 0;

        foreach (NavMeshAgent agent in agents)
        {
            if (agent == null || !agent.enabled || agent.GetComponent<HandEnemy>() != null) continue;
            BaseEnemy enemy = agent.GetComponent<BaseEnemy>();
            if (enemy != null && enemy.IsDead) continue;
            if (agent.isOnNavMesh) continue;

            if (NavMesh.SamplePosition(agent.transform.position, out NavMeshHit hit, 25f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                bound++;
            }
            else
            {
                Debug.LogWarning($"[NavMeshBootstrap] Агент '{agent.name}' вне навимеша — останется на месте.");
            }
        }

        if (bound > 0)
            Debug.Log($"[NavMeshBootstrap] Привязано агентов: {bound}/{agents.Length}");
    }
}
