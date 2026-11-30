using UnityEngine;

public class DoorTeleport : MonoBehaviour, IInteractable
{
    [Header("Teleport Settings")]
    [SerializeField] private Transform destination;

    [Header("Interaction Hint")]
    [SerializeField] private string hintText = "[E] Войти";

    public string GetHintText() => hintText;
    public bool CanInteract() => destination != null;

    public void Interact(GameObject interactor)
    {
        if (destination == null) return;

        Rigidbody2D rb = interactor.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.position = destination.position;
        else
            interactor.transform.position = destination.position;
    }
}