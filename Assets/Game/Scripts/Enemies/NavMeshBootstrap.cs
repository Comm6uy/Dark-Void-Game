using UnityEngine;
using NavMeshPlus.Components;

/// <summary>
/// Печёт 2D-навимеш при старте уровня. Без этого NavMeshAgent'ы врагов
/// остаются вне навимеша (m_NavMeshData пустой) и не двигаются.
/// </summary>
[DefaultExecutionOrder(-100)]
public class NavMeshBootstrap : MonoBehaviour
{
    [SerializeField] private NavMeshSurface surface;
    [Tooltip("Перепекать навимеш при каждом старте уровня")]
    [SerializeField] private bool rebuildOnStart = true;

    private void Awake()
    {
        if (surface == null)
            surface = FindAnyObjectByType<NavMeshSurface>();

        if (surface == null)
        {
            Debug.LogWarning("[NavMeshBootstrap] На сцене нет NavMeshSurface — враги будут двигаться напрямую (без обхода стен).");
            return;
        }

        if (rebuildOnStart)
        {
            surface.BuildNavMesh();
            Debug.Log("[NavMeshBootstrap] 2D-навимеш перепечён.");
        }
    }
}
