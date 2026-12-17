using System;
using UnityEngine;
using UnityEngine.UI;
using YG;

/// <summary>Только отображение HP: смена готовых спрайтов, без изменения здоровья и GameOver.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PlayerFaceUI : MonoBehaviour
{
    public enum FaceState { Health3, HurtTo2, Health2, HurtTo1, Health1, FatalHit, Dead }

    [Serializable]
    private sealed class FaceAnimation
    {
        public Sprite[] frames = Array.Empty<Sprite>();
        [Tooltip("2.5 FPS = 400 мс на кадр; три кадра = 1.2 секунды.")]
        [Range(1f, 30f)] public float framesPerSecond = 2.5f;

        public bool IsValid
        {
            get
            {
                if (frames == null || frames.Length == 0) return false;
                foreach (Sprite frame in frames)
                    if (frame == null) return false;
                return true;
            }
        }
    }

    [SerializeField] private Image faceImage;
    [Tooltip("Игрок сцены. Если не назначен, используется PlayerHealth.Instance.")]
    [SerializeField] private PlayerHealth healthSource;
    [Header("Строки раскадровки; порядок кадров слева направо")]
    [SerializeField] private FaceAnimation health3 = new FaceAnimation();
    [SerializeField] private FaceAnimation hurtTo2 = new FaceAnimation();
    [SerializeField] private FaceAnimation health2 = new FaceAnimation();
    [SerializeField] private FaceAnimation hurtTo1 = new FaceAnimation();
    [SerializeField] private FaceAnimation health1 = new FaceAnimation();
    [SerializeField] private FaceAnimation fatalHit = new FaceAnimation();
    [SerializeField] private FaceAnimation dead = new FaceAnimation();
    [Header("Предпросмотр без Play Mode")]
    [SerializeField] private FaceState previewState;
    [SerializeField, Min(0)] private int previewFrame;

    private PlayerHealth boundHealth;
    private FaceState state;
    private int observedHealth;
    private int beganOnFrame;
    private float frameCursor;
    private bool pendingBind, subscribed, warnedMissingSource, warnedInvalid, presentationDirty = true;

    private static bool ExternalPause => YG2.isPauseGame || YG2.nowAdsShow;

    private void OnEnable()
    {
        presentationDirty = true;
        if (!Application.IsPlaying(gameObject)) return;
        pendingBind = true;
        GameEvents.OnPlayerRevived += SynchronizeHealth;
        subscribed = true;
    }

    private void Start()
    {
        if (Application.IsPlaying(gameObject)) BindConfiguredSource();
    }

    /// <summary>Точка переподключения HUD при замене игрока. Не меняет HP источника.</summary>
    public void Bind(PlayerHealth source)
    {
        healthSource = source;
        if (!Application.IsPlaying(gameObject) || !isActiveAndEnabled)
        {
            pendingBind = true;
            presentationDirty = true;
            return;
        }
        UnsubscribeHealth();
        boundHealth = source;
        pendingBind = source == null;
        if (boundHealth == null) return;
        warnedMissingSource = false;
        boundHealth.OnHealthChanged += HandleHealthChanged;
        observedHealth = Mathf.Max(0, boundHealth.CurrentHealth);
        Begin(IdleState(observedHealth));
    }

    private void BindConfiguredSource()
    {
        if (!TryValidate(out string error))
        {
            if (!warnedInvalid) Debug.LogError("[PlayerFaceUI] " + error, this);
            warnedInvalid = true;
            pendingBind = false;
            return;
        }
        warnedInvalid = false;
        PlayerHealth source = healthSource != null ? healthSource : PlayerHealth.Instance;
        Bind(source);
        if (source == null && !warnedMissingSource)
        {
            warnedMissingSource = true;
            Debug.LogWarning("[PlayerFaceUI] PlayerHealth пока не найден; ожидаем игрока или вызов Bind.", this);
        }
    }

    private void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject))
        {
            FaceAnimation preview = AnimationFor(previewState);
            if (faceImage != null && preview != null && preview.IsValid)
                ShowFrame(preview, Mathf.Clamp(previewFrame, 0, preview.frames.Length - 1));
            return;
        }
        if (pendingBind || (healthSource != null && boundHealth != healthSource))
            BindConfiguredSource(); // После Awake игрока; не ищем объекты сцены каждый кадр.
        if (boundHealth == null || faceImage == null) return;
        FaceAnimation animation = AnimationFor(state);
        if (animation == null || !animation.IsValid) return;
        if (presentationDirty)
            ShowFrame(animation, Mathf.Clamp(Mathf.FloorToInt(frameCursor), 0, animation.frames.Length - 1));
        if (ExternalPause) return;
        if (observedHealth > 0 && Time.timeScale <= 0f) return;
        // Событие могло прийти в Update этого же кадра: его deltaTime относится
        // ещё к предыдущему кадру, не расходуем им только что запущенный удар.
        if (beganOnFrame == Time.frameCount) return;

        // Пока жив — обычная игровая пауза. При смерти GameOver уже остановил время,
        // но смертельный удар и умершее лицо продолжаются под общим затемнением HUD.
        float delta = observedHealth <= 0 ? Time.unscaledDeltaTime : Time.deltaTime;
        frameCursor += delta * Mathf.Clamp(animation.framesPerSecond, 1f, 30f);
        if (IsTransition(state) && frameCursor >= animation.frames.Length)
        {
            Begin(IdleState(observedHealth));
            return;
        }
        if (!IsTransition(state)) frameCursor %= animation.frames.Length;
        ShowFrame(animation, Mathf.Clamp(Mathf.FloorToInt(frameCursor), 0, animation.frames.Length - 1));
    }

    private void HandleHealthChanged(int current, int maximum)
    {
        current = Mathf.Max(0, current);
        int previous = observedHealth;
        if (current == previous) return; // Лечение при полном HP не перезапускает цикл.
        observedHealth = current;
        Begin(StateAfterChange(previous, current));
    }

    private void SynchronizeHealth()
    {
        if (boundHealth != null)
            HandleHealthChanged(boundHealth.CurrentHealth, boundHealth.MaxHealth);
    }

    private void Begin(FaceState next)
    {
        state = next;
        frameCursor = 0f;
        beganOnFrame = Time.frameCount;
        FaceAnimation animation = AnimationFor(next);
        if (animation != null && animation.IsValid) ShowFrame(animation, 0);
    }

    private void ShowFrame(FaceAnimation animation, int frame)
    {
        Sprite sprite = animation.frames[frame];
        if (faceImage.sprite != sprite) faceImage.sprite = sprite;
        presentationDirty = false;
    }

    private static bool IsTransition(FaceState value) =>
        value == FaceState.HurtTo2 || value == FaceState.HurtTo1 || value == FaceState.FatalHit;

    private static FaceState IdleState(int hp) =>
        hp <= 0 ? FaceState.Dead : hp == 1 ? FaceState.Health1 : hp == 2 ? FaceState.Health2 : FaceState.Health3;

    private static FaceState StateAfterChange(int previous, int current) =>
        current < previous
            ? current <= 0 ? FaceState.FatalHit : current == 1 ? FaceState.HurtTo1 : FaceState.HurtTo2
            : IdleState(current);

    private FaceAnimation AnimationFor(FaceState value)
    {
        switch (value)
        {
            case FaceState.Health3: return health3;
            case FaceState.HurtTo2: return hurtTo2;
            case FaceState.Health2: return health2;
            case FaceState.HurtTo1: return hurtTo1;
            case FaceState.Health1: return health1;
            case FaceState.FatalHit: return fatalHit;
            default: return dead;
        }
    }

    public bool TryValidate(out string error)
    {
        error = null;
        if (faceImage == null) error = "Не назначен Face Image.";
        else
            foreach (FaceState value in Enum.GetValues(typeof(FaceState)))
            {
                FaceAnimation animation = AnimationFor(value);
                if (animation == null || !animation.IsValid)
                {
                    error = value + ": массив Frames пуст или содержит отсутствующий Sprite.";
                    break;
                }
            }
        return error == null;
    }

    private void OnValidate() => presentationDirty = true;

    private void UnsubscribeHealth()
    {
        if (boundHealth != null) boundHealth.OnHealthChanged -= HandleHealthChanged;
        boundHealth = null;
    }

    private void OnDisable()
    {
        UnsubscribeHealth();
        if (subscribed) GameEvents.OnPlayerRevived -= SynchronizeHealth;
        subscribed = false;
        pendingBind = true;
    }
}
