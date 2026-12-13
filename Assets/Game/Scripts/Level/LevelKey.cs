using UnityEngine;

/// <summary>Ключ от выхода: подбирается автоматически при касании игроком.</summary>
[RequireComponent(typeof(Collider2D))]
public class LevelKey : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";

    private bool collected;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag(playerTag)) return;

        collected = true;
        GameManager.Instance?.CollectKey();
        Debug.Log("[LevelKey] Ключ от выхода подобран.");
        Destroy(gameObject);
    }
}
