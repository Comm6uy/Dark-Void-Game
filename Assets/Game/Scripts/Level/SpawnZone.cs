using UnityEngine;

/// <summary>
/// Маркер зоны спавна. Зоны расставляются вручную на сцене,
/// дополнительный слой-копия пола не используется.
/// </summary>
public abstract class SpawnZone : MonoBehaviour
{
    [Tooltip("Если в комнате несколько точек — укажите им одинаковый Id. Пусто = уникальная зона.")]
    [SerializeField] protected string roomId = "";

    [Range(0f, 1f)]
    [Tooltip("Шанс использования этой зоны")]
    [SerializeField] protected float spawnChance = 1f;

    public string RoomId => string.IsNullOrWhiteSpace(roomId)
        ? $"Zone_{GetInstanceID()}"
        : roomId.Trim();

    public float SpawnChance => spawnChance;

    protected virtual Color GizmoColor => new Color(1f, 0.85f, 0.2f, 0.75f);

    protected virtual void OnDrawGizmos()
    {
        Gizmos.color = GizmoColor;
        Gizmos.DrawWireCube(transform.position, new Vector3(0.8f, 0.8f, 0.1f));
    }
}
