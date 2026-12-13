using UnityEngine;

/// <summary>Записка на полу: открывает полноэкранную картинку и ставит игру на паузу.</summary>
[RequireComponent(typeof(Collider2D))]
public class NoteInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string hintText = "[E] Прочитать";
    [SerializeField] private Sprite noteSprite;

    public Sprite NoteSprite => noteSprite;

    public string GetHintText() => hintText;

    public bool CanInteract() => NoteReader.Instance == null || !NoteReader.Instance.IsOpen;

    public void Interact(GameObject interactor)
    {
        NoteReader.Instance?.Open(this);
    }
}
