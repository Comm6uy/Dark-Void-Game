using System;
using UnityEngine;

/// <summary>
/// Единый компонент для всех дверей: обычный переход и выход с уровня.
/// Вешается на тот же Collider2D, что и раньше (объект InteractionTrigger),
/// отдельные коллайдеры для интерактивности не создаются.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Тип двери")]
    [Tooltip("Если включено — дверь завершает уровень (нужен ключ)")]
    [SerializeField] private bool isExit = false;

    [Tooltip("Куда телепортировать игрока для обычной двери")]
    [SerializeField] private Transform destination;

    [Header("Подсказки")]
    [SerializeField] private string hintText = "[E] Войти";
    [SerializeField] private string lockedHintText = "Закрыто (нужен ключ)";
    [SerializeField] private string unlockedHintText = "[E] Выйти с уровня";

    [Header("Настройки уровня")]
    [Tooltip("Оставьте -1, чтобы брать Current Level Id из GameManager")]
    [SerializeField] private int overrideLevelId = -1;

    public event Action OnLockedInteract;
    public event Action OnExitOpened;

    private bool isCompleted;

    public bool IsExit => isExit;

    public string GetHintText()
    {
        if (!isExit) return hintText;

        bool hasKey = GameManager.Instance != null && GameManager.Instance.HasLevelKey;
        return hasKey ? unlockedHintText : lockedHintText;
    }

    public bool CanInteract() => !isCompleted && (isExit || destination != null);

    public void Interact(GameObject interactor)
    {
        if (isCompleted) return;

        if (isExit)
        {
            bool hasKey = GameManager.Instance != null && GameManager.Instance.HasLevelKey;
            if (!hasKey)
            {
                OnLockedInteract?.Invoke();
                Debug.Log("[DoorInteractable] Дверь заперта — сначала найдите ключ!");
                return;
            }

            isCompleted = true;
            GameManager.Instance.ConsumeLevelKey();
            OnExitOpened?.Invoke();
            GameManager.Instance.CompleteLevel(overrideLevelId);
            return;
        }

        if (destination == null) return;

        Rigidbody2D rb = interactor.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.position = destination.position;
        else
            interactor.transform.position = destination.position;
    }
}
