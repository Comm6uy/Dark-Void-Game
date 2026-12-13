using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Просмотр записки. Ставит Time.timeScale = 0, чем замораживает таймер уровня,
/// батарею фонарика, спавн, врагов и их таймеры. Закрытие по E работает на
/// unscaled-вводе, потому что PlayerInteractor при timeScale == 0 не активен.
/// </summary>
public class NoteReader : MonoBehaviour
{
    public static NoteReader Instance { get; private set; }

    [SerializeField] private Key closeKey = Key.E;
    [SerializeField] private int sortingOrder = 100;

    private GameObject panel;
    private Image noteImage;
    private NoteInteractable current;
    private float nextToggleTime;

    public bool IsOpen => current != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CreateUi();
        nextToggleTime = Time.unscaledTime + 0.25f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Open(NoteInteractable note)
    {
        if (IsOpen || note == null) return;

        current = note;
        if (noteImage != null) noteImage.sprite = note.NoteSprite;
        panel.SetActive(true);
        nextToggleTime = Time.unscaledTime + 0.25f;
        GameManager.Instance?.SetPaused(true);
    }

    public void Close()
    {
        if (!IsOpen) return;

        current = null;
        panel.SetActive(false);
        nextToggleTime = Time.unscaledTime + 0.25f;
        GameManager.Instance?.SetPaused(false);
    }

    private void Update()
    {
        if (!IsOpen || Time.unscaledTime < nextToggleTime) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current[closeKey].wasPressedThisFrame)
            Close();
    }

    private void CreateUi()
    {
        panel = new GameObject("NoteReaderPanel", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        panel.transform.SetParent(transform, false);

        Canvas canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject imageObject = new GameObject("NoteImage", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(panel.transform, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        noteImage = imageObject.GetComponent<Image>();
        noteImage.color = Color.white;
        noteImage.preserveAspect = true;

        panel.SetActive(false);
    }
}
