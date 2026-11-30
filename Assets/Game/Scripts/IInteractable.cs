using UnityEngine;

public interface IInteractable
{
    string GetHintText();
    bool CanInteract();
    void Interact(GameObject interactor);
}