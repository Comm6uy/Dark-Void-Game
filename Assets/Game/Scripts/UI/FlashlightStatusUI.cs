using UnityEngine;
using UnityEngine.UI;

/// <summary>Представление существующего источника энергии, без управления светом или зарядом.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class FlashlightStatusUI : MonoBehaviour
{
    private enum EnergyVisualState { Normal, Low, Off }

    [SerializeField] private BaseFlashlight flashlightSource;
    [Header("Существующие элементы HUD")]
    [SerializeField] private Slider energySlider;
    [SerializeField] private Image flashlightIcon, barBorder, barFill, barBackground;
    [SerializeField] private Sprite onIcon, offIcon;
    [Header("Цвет рамки и заполнения")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color lowColor = new Color(0.7f, 0f, 0f, 1f);
    [SerializeField] private Color offColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    [SerializeField] private Color emptyColor = Color.black;
    [SerializeField, Range(0f, 1f)] private float lowChargeThreshold = 0.25f;
    [Header("Предпросмотр без Play Mode")]
    [SerializeField] private bool previewLightOn = true;
    [SerializeField, Range(0f, 1f)] private float previewCharge = 0.65f;

    private BaseFlashlight boundFlashlight;
    private bool pendingBind, subscribed, presentationDirty = true, warnedInvalid;

    private void OnEnable()
    {
        presentationDirty = true;
        if (!Application.IsPlaying(gameObject)) return;
        pendingBind = true;
        GameEvents.OnPlayerRevived += RefreshFromSource;
        subscribed = true;
    }

    private void Start()
    {
        if (Application.IsPlaying(gameObject)) Bind(flashlightSource);
    }

    /// <summary>Для будущей экипировки другого фонаря: отписать старый и подключить новый источник.</summary>
    public void Bind(BaseFlashlight source)
    {
        flashlightSource = source;
        if (!Application.IsPlaying(gameObject) || !isActiveAndEnabled)
        {
            pendingBind = true;
            presentationDirty = true;
            return;
        }
        UnsubscribeCharge();
        pendingBind = false;
        if (!TryValidate(out string error))
        {
            if (!warnedInvalid) Debug.LogError("[FlashlightStatusUI] " + error, this);
            warnedInvalid = true;
            return;
        }
        boundFlashlight = source;
        if (boundFlashlight == null)
        {
            if (!warnedInvalid)
                Debug.LogWarning("[FlashlightStatusUI] Не назначен Flashlight Source. Подключите его через Inspector или Bind.", this);
            warnedInvalid = true;
            Render(0f, false);
            return;
        }
        warnedInvalid = false;
        // Action используется через +=/-=, чтобы не удалить чужих подписчиков.
        boundFlashlight.OnChargeChanged += HandleChargeChanged;
        RefreshFromSource();
    }

    private void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject))
        {
            if (presentationDirty && TryValidate(out _)) Render(previewCharge, previewLightOn);
            return;
        }
        if (pendingBind || boundFlashlight != flashlightSource) Bind(flashlightSource);
        if (presentationDirty) RefreshFromSource();
    }

    private void HandleChargeChanged(float ratio, bool recharging)
    {
        if (boundFlashlight == null) return;
        // recharging НЕ равно !IsOn: полностью заряженный выключенный фонарь
        // передаёт false. Физическое мигание яркости тоже не меняет IsOn.
        Render(ratio, boundFlashlight.IsOn);
    }

    private void RefreshFromSource()
    {
        if (boundFlashlight != null) Render(boundFlashlight.ChargeRatio, boundFlashlight.IsOn);
    }

    private void Render(float ratio, bool isOn)
    {
        ratio = Mathf.Clamp01(ratio);
        EnergyVisualState state = ResolveState(ratio, isOn, Mathf.Clamp01(lowChargeThreshold));
        Color tint = state == EnergyVisualState.Off ? offColor :
            state == EnergyVisualState.Low ? lowColor : normalColor;
        // Slider уже управляет Fill Rect; не меняем геометрию, диапазон и события вручную.
        energySlider.SetValueWithoutNotify(Mathf.Lerp(energySlider.minValue, energySlider.maxValue, ratio));
        Sprite icon = isOn ? onIcon : offIcon;
        if (flashlightIcon.sprite != icon) flashlightIcon.sprite = icon;
        if (barBorder.color != tint) barBorder.color = tint;
        if (barFill.color != tint) barFill.color = tint;
        if (barBackground.color != emptyColor) barBackground.color = emptyColor;
        presentationDirty = false;
    }

    private static EnergyVisualState ResolveState(float ratio, bool isOn, float threshold) =>
        !isOn ? EnergyVisualState.Off : ratio <= threshold ? EnergyVisualState.Low : EnergyVisualState.Normal;

    public bool TryValidate(out string error)
    {
        error = null;
        if (energySlider == null) error = "Не назначен Energy Slider.";
        else if (flashlightIcon == null) error = "Не назначен Flashlight Icon.";
        else if (barBorder == null || barFill == null || barBackground == null)
            error = "Не назначены Bar Border / Bar Fill / Bar Background.";
        else if (onIcon == null || offIcon == null) error = "Не назначены On Icon / Off Icon (Sprite).";
        else if (energySlider.fillRect != barFill.rectTransform)
            error = "Fill Rect у Slider должен указывать на Bar Fill.";
        return error == null;
    }

    private void OnValidate() => presentationDirty = true;

    private void UnsubscribeCharge()
    {
        if (boundFlashlight != null) boundFlashlight.OnChargeChanged -= HandleChargeChanged;
        boundFlashlight = null;
    }

    private void OnDisable()
    {
        UnsubscribeCharge();
        if (subscribed) GameEvents.OnPlayerRevived -= RefreshFromSource;
        subscribed = false;
        pendingBind = true;
    }
}
