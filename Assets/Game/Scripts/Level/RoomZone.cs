using UnityEngine;

/// <summary>
/// Триггер комнаты. Пока игрок внутри любой комнаты, все враги замирают
/// (не двигаются, не реагируют на свет и не тикают своими таймерами).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RoomZone : MonoBehaviour
{
    [SerializeField] private string roomName = "Комната";

    private static int playersInside;
    private bool containsPlayer;

    /// <summary>Игрок находится в комнате (в одной или нескольких).</summary>
    public static bool IsPlayerInRoom => playersInside > 0;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || containsPlayer) return;

        containsPlayer = true;
        playersInside++;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || !containsPlayer) return;

        containsPlayer = false;
        playersInside = Mathf.Max(0, playersInside - 1);
    }

    private void OnDisable()
    {
        if (!containsPlayer) return;

        containsPlayer = false;
        playersInside = Mathf.Max(0, playersInside - 1);
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = new Color(0.3f, 1f, 0.55f, 0.35f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
    }
}
