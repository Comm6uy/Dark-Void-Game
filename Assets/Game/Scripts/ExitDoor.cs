using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExitDoor : MonoBehaviour, IInteractable
{
    [Header("Подсказки")]
    [SerializeField] private string lockedHintText = "Закрыто (нужен ключ)";
    [SerializeField] private string unlockedHintText = "[E] Выйти с уровня";

    [Header("Настройки уровня")]
    [Tooltip("Оставьте -1, чтобы брать Current Level Id из GameManager")]
    [SerializeField] private int overrideLevelId = -1;

    // События-заготовки под звуки на 6-м этапе (запертая дверь / открытие)
    public event Action OnLockedInteract;
    public event Action OnExitOpened;

    private bool isCompleted = false;

    public string GetHintText()
    {
        bool hasKey = GameManager.Instance != null && GameManager.Instance.HasLevelKey;
        return hasKey ? unlockedHintText : lockedHintText;
    }

    public bool CanInteract() => !isCompleted;

    public void Interact(GameObject interactor)
    {
        if (isCompleted) return;

        bool hasKey = GameManager.Instance != null && GameManager.Instance.HasLevelKey;
        if (!hasKey)
        {
            OnLockedInteract?.Invoke();
            Debug.Log("[ExitDoor] Дверь заперта — сначала найдите ключ в сундуках!");
            return;
        }

        isCompleted = true;
        OnExitOpened?.Invoke();
        GameManager.Instance.CompleteLevel(overrideLevelId);
    }
}