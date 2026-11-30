using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Подсказка над игроком")]
    [SerializeField] private GameObject interactionHintCanvas;
    [SerializeField] private TMP_Text interactionHintText;

    [Header("Управление")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private float interactCooldown = 0.15f;

    private readonly List<IInteractable> nearbyInteractables = new List<IInteractable>();
    private IInteractable currentTarget;
    private float nextInteractTime;

    void Start()
    {
        if (interactionHintCanvas != null)
            interactionHintCanvas.SetActive(false);
    }

    void Update()
    {
        UpdateCurrentTarget();

        if (currentTarget == null) return;
        if (Time.timeScale == 0f || Time.time < nextInteractTime) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current[interactKey].wasPressedThisFrame)
        {
            nextInteractTime = Time.time + interactCooldown;
            currentTarget.Interact(gameObject);
            UpdateCurrentTarget();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IInteractable interactable = other.GetComponentInParent<IInteractable>();
        if (interactable != null && !nearbyInteractables.Contains(interactable))
        {
            nearbyInteractables.Add(interactable);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        IInteractable interactable = other.GetComponentInParent<IInteractable>();
        if (interactable != null)
        {
            nearbyInteractables.Remove(interactable);
        }
    }

    private void UpdateCurrentTarget()
    {
        IInteractable bestTarget = null;
        float bestSqrDist = float.MaxValue;

        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            IInteractable item = nearbyInteractables[i];
            MonoBehaviour mb = item as MonoBehaviour;

            // Чистим удалённые или выключенные объекты
            if (mb == null || !mb.gameObject.activeInHierarchy)
            {
                nearbyInteractables.RemoveAt(i);
                continue;
            }

            if (!item.CanInteract()) continue;

            float sqrDist = (mb.transform.position - transform.position).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestTarget = item;
            }
        }

        if (bestTarget != null)
        {
            currentTarget = bestTarget;

            if (interactionHintText != null)
                interactionHintText.text = currentTarget.GetHintText();

            if (interactionHintCanvas != null && !interactionHintCanvas.activeSelf)
                interactionHintCanvas.SetActive(true);
        }
        else if (currentTarget != null)
        {
            // Скрываем подсказку только когда ушли от нашей цели
            currentTarget = null;

            if (interactionHintCanvas != null)
                interactionHintCanvas.SetActive(false);
        }
    }
}