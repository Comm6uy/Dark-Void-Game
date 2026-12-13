using UnityEngine;

/// <summary>
/// Маркер зоны спавна врагов. Размещается вручную, желательно вне камеры.
/// </summary>
public class EnemySpawnZone : SpawnZone
{
    [Tooltip("Радиус разброса точки спавна вокруг маркера")]
    [SerializeField] private float spawnRadius = 1.5f;

    public float SpawnRadius => spawnRadius;

    protected override Color GizmoColor => new Color(1f, 0.3f, 0.35f, 0.85f);

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
