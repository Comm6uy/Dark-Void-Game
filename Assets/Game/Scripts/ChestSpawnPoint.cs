using UnityEngine;

public class ChestSpawnPoint : MonoBehaviour
{
    [Tooltip("Если в комнате несколько возможных мест под сундук — укажите им одинаковый Room Id. Если место одно, оставьте пустым.")]
    [SerializeField] private string roomId = "";

    [Range(0f, 1f)]
    [Tooltip("Шанс появления сундука в этой комнате (0.6 = 60%)")]
    [SerializeField] private float spawnChance = 0.6f;

    public string RoomId => string.IsNullOrWhiteSpace(roomId) ? $"Point_{GetEntityId()}" : roomId.Trim();
    public float SpawnChance => spawnChance;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.75f);
        Gizmos.DrawWireCube(transform.position, new Vector3(0.8f, 0.8f, 0.1f));
    }
}