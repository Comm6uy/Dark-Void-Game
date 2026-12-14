using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using System;

/// <summary>
/// Ручной фонарик: свет включается/выключается кликом ЛКМ.
/// Пока включён — тратит заряд; пока выключен — восстанавливает его.
/// Аура вокруг игрока и сумеречное зрение урон не наносят и гаснут только вместе с основным конусом.
/// </summary>
public class BaseFlashlight : MonoBehaviour
{
    public enum FlashlightState
    {
        On,        // Светит стабильно, расходует заряд
        Blinking,  // Низкий заряд: мигает, всё ещё считается включённым
        Off        // Выключен вручную или разряжен: идёт перезарядка
    }

    [Header("Батарея")]
    [Tooltip("Ёмкость батареи в секундах непрерывного свечения")]
    [SerializeField] protected float activeDuration = 12f;

    [Tooltip("За сколько секунд до конца заряда начинает мигать")]
    [SerializeField] protected float blinkWarningTime = 3f;

    [Tooltip("Сколько секунд длится полная перезарядка")]
    [SerializeField] protected float cooldownDuration = 5f;

    [Header("Источники света")]
    [SerializeField] protected Light2D mainLight;        // Основной свет (защищает от монстров)
    [SerializeField] protected Light2D weakBlueLight;    // Сумеречное зрение / темновая адаптация
    [SerializeField] protected Light2D playerAuraLight;  // Аура фонарика (360°), принадлежит фонарю

    [Header("Настройки ауры фонарика (360°)")]
    [SerializeField] protected Color auraActiveColor = Color.white;
    [SerializeField] protected Color auraCooldownColor = new Color(0.10f, 0.20f, 0.45f, 1f);
    [Range(0.1f, 1f)]
    [Tooltip("Множитель яркости ауры, когда основной свет выключен")]
    [SerializeField] protected float auraCooldownIntensityMultiplier = 0.85f;

    [Header("Настройки мигания")]
    [SerializeField] protected float blinkSpeed = 18f;
    [SerializeField] protected float minBlinkIntensityMultiplier = 0.25f;

    [Header("Плавность перехода (темновая адаптация)")]
    [Tooltip("За сколько секунд гаснет основной фонарик")]
    [SerializeField] protected float mainFadeOutDuration = 0.3f;

    [Tooltip("За сколько секунд разгорается основной фонарик")]
    [SerializeField] protected float mainFadeInDuration = 0.25f;

    [Tooltip("За сколько секунд глаза привыкают к темноте (синий конус и аура)")]
    [SerializeField] protected float darkAdaptationFadeInDuration = 0.9f;

    [Tooltip("За сколько секунд возвращается обычный свет после включения")]
    [SerializeField] protected float darkAdaptationFadeOutDuration = 0.25f;

    [Tooltip("Если снята — сумеречное зрение появляется только когда фонарь выключен")]
    [SerializeField] protected bool alwaysShowWeakLight = false;

    [Tooltip("В режиме 'Последней надежды' основной конус гаснет напрочь и больше не включается")]
    [SerializeField] protected bool turnOffImmediatelyOnTimeExpired = true;

    public bool CanRecharge { get; protected set; } = true;

    public FlashlightState CurrentState { get; protected set; } = FlashlightState.Off;

    /// <summary>Для LightDetector: защиты нет, когда основной свет выключен.</summary>
    public bool IsOn => CurrentState == FlashlightState.On || CurrentState == FlashlightState.Blinking;

    /// <summary>Основной конус — используется спавнером врагов, чтобы не спавнить в луче.</summary>
    public Light2D MainLight => mainLight;

    /// <summary>Оставшийся заряд в секундах (для UI и отладки).</summary>
    public float Energy => energy;
    public float EnergyCapacity => Mathf.Max(0.01f, activeDuration);
    public float ChargeRatio => Mathf.Clamp01(energy / EnergyCapacity);

    private bool isUnlimitedEnergyActive = false;
    public bool IsUnlimitedEnergyActive
    {
        get => isUnlimitedEnergyActive;
        set
        {
            isUnlimitedEnergyActive = value;
            if (isUnlimitedEnergyActive)
            {
                // Бустер безлимитной энергии разрешает включение даже после разряда.
                requiresFullRecharge = false;
                if (!isForcedOff && !IsOn && energy <= 0f)
                    energy = Mathf.Max(energy, 0.01f);
                if (!isForcedOff && !IsOn)
                    EnterOn(instant: false);
            }
        }
    }

    public Action<float, bool> OnChargeChanged;

    protected float stateTimer;              // таймер перезарядки
    protected float energy;                  // текущий заряд в секундах
    protected float defaultMainIntensity = 1f;
    protected float defaultWeakIntensity = 0.4f;
    protected float defaultAuraIntensity = 0.5f;

    private bool isForcedOff;                // принудительное выключение (00:00)
    private bool requiresFullRecharge;       // после полного разряда можно включить только полностью заряженным
    private float auraCooldownBlend = 0f;    // 0 = включён, 1 = выключен

    protected virtual void Awake()
    {
        if (mainLight != null)
            defaultMainIntensity = mainLight.intensity;

        if (weakBlueLight != null)
            defaultWeakIntensity = weakBlueLight.intensity;

        if (playerAuraLight != null)
            defaultAuraIntensity = playerAuraLight.intensity;

        energy = EnergyCapacity;
    }

    protected virtual void Start()
    {
        EnterOff(instant: true);

        if (GameManager.Instance != null)
            GameManager.Instance.OnTimeExpired += HandleTimeExpired;
    }

    protected virtual void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnTimeExpired -= HandleTimeExpired;
    }

    private void HandleTimeExpired()
    {
        CanRecharge = false;

        if (turnOffImmediatelyOnTimeExpired)
        {
            // Выключаем только основной конус. Сумеречное зрение и аура остаются.
            isForcedOff = true;
            requiresFullRecharge = true;
            EnterOff(instant: false);
        }
    }

    protected virtual void Update()
    {
        HandleInput();

        if (IsOn)
            HandleOnState();
        else
            HandleOffState();

        UpdateLightTransitions();
    }

    private void HandleInput()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (Time.timeScale == 0f) return;
        if (GameManager.Instance != null && GameManager.Instance.IsTimerPaused) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (IsOn)
        {
            EnterOff(instant: false);
            return;
        }

        if (isForcedOff) return;

        if (energy <= 0f && !isUnlimitedEnergyActive)
        {
            // Разряжен: кнопка не срабатывает (звук ошибки — заготовка события).
            OnEmptyTriggered();
            return;
        }

        if (requiresFullRecharge && energy < EnergyCapacity - 0.001f && !isUnlimitedEnergyActive)
        {
            // Полностью разряжен — ждём полного восстановления заряда.
            OnEmptyTriggered();
            return;
        }

        EnterOn(instant: false);
    }

    private void HandleOnState()
    {
        if (!isUnlimitedEnergyActive)
            energy -= Time.deltaTime;

        if (energy <= 0f)
        {
            energy = 0f;
            requiresFullRecharge = true;
            EnterOff(instant: false);
            return;
        }

        if (energy <= blinkWarningTime && CurrentState != FlashlightState.Blinking)
        {
            CurrentState = FlashlightState.Blinking;
            OnBlinkStarted();
        }
        else if (energy > blinkWarningTime && CurrentState == FlashlightState.Blinking)
        {
            CurrentState = FlashlightState.On;
        }

        if (CurrentState == FlashlightState.Blinking && mainLight != null)
        {
            float flicker = Mathf.PingPong(Time.time * blinkSpeed, 1f);
            mainLight.intensity = Mathf.Lerp(
                defaultMainIntensity * minBlinkIntensityMultiplier,
                defaultMainIntensity,
                flicker
            );
        }

        OnChargeChanged?.Invoke(ChargeRatio, false);
    }

    private void HandleOffState()
    {
        if (!CanRecharge || isForcedOff)
        {
            OnChargeChanged?.Invoke(ChargeRatio, true);
            return;
        }

        if (energy >= EnergyCapacity)
        {
            stateTimer = 0f;
            requiresFullRecharge = false;
            OnChargeChanged?.Invoke(1f, false);
            return;
        }

        // Восстанавливаем ровно столько, сколько было потрачено, без скачков.
        stateTimer = Mathf.Max(0f, stateTimer - Time.deltaTime);
        float rechargeSpeed = EnergyCapacity / Mathf.Max(0.01f, cooldownDuration);
        energy = Mathf.Min(EnergyCapacity, energy + rechargeSpeed * Time.deltaTime);
        OnChargeChanged?.Invoke(ChargeRatio, true);
    }

    private void UpdateLightTransitions()
    {
        // 1. Плавное затухание / разгорание основного конуса.
        // В Blinking интенсивность задаёт мигание — здесь её не трогаем.
        if (mainLight != null)
        {
            if (CurrentState == FlashlightState.On)
            {
                if (!mainLight.enabled) mainLight.enabled = true;

                float speed = defaultMainIntensity / Mathf.Max(0.01f, mainFadeInDuration);
                mainLight.intensity = Mathf.MoveTowards(mainLight.intensity, defaultMainIntensity, speed * Time.deltaTime);
            }
            else if (CurrentState == FlashlightState.Off && mainLight.enabled)
            {
                float speed = defaultMainIntensity / Mathf.Max(0.01f, mainFadeOutDuration);
                mainLight.intensity = Mathf.MoveTowards(mainLight.intensity, 0f, speed * Time.deltaTime);

                if (mainLight.intensity <= 0.001f)
                {
                    mainLight.intensity = 0f;
                    mainLight.enabled = false;
                }
            }
        }

        // 2. Сумеречное зрение: включается, когда основного света нет.
        if (weakBlueLight != null)
        {
            float targetWeak = (!IsOn || alwaysShowWeakLight) ? defaultWeakIntensity : 0f;

            float duration = (weakBlueLight.intensity < targetWeak)
                ? darkAdaptationFadeInDuration
                : darkAdaptationFadeOutDuration;

            if (targetWeak > 0f && !weakBlueLight.enabled)
                weakBlueLight.enabled = true;

            float speed = defaultWeakIntensity / Mathf.Max(0.01f, duration);
            weakBlueLight.intensity = Mathf.MoveTowards(weakBlueLight.intensity, targetWeak, speed * Time.deltaTime);

            if (targetWeak <= 0f && weakBlueLight.intensity <= 0.001f)
            {
                weakBlueLight.intensity = 0f;
                weakBlueLight.enabled = false;
            }
        }

        // 3. Плавная смена цвета и яркости ауры фонарика.
        if (playerAuraLight != null)
        {
            float targetBlend = IsOn ? 0f : 1f;
            float duration = (targetBlend > auraCooldownBlend)
                ? darkAdaptationFadeInDuration
                : darkAdaptationFadeOutDuration;

            auraCooldownBlend = Mathf.MoveTowards(
                auraCooldownBlend,
                targetBlend,
                Time.deltaTime / Mathf.Max(0.01f, duration)
            );

            playerAuraLight.color = Color.Lerp(auraActiveColor, auraCooldownColor, auraCooldownBlend);
            playerAuraLight.intensity = Mathf.Lerp(
                defaultAuraIntensity,
                defaultAuraIntensity * auraCooldownIntensityMultiplier,
                auraCooldownBlend
            );
        }
    }

    protected virtual void EnterOn(bool instant = false)
    {
        CurrentState = FlashlightState.On;
        stateTimer = 0f;

        if (mainLight != null)
        {
            mainLight.enabled = true;
            if (instant)
                mainLight.intensity = defaultMainIntensity;
        }

        if (weakBlueLight != null && instant)
        {
            weakBlueLight.intensity = alwaysShowWeakLight ? defaultWeakIntensity : 0f;
            weakBlueLight.enabled = alwaysShowWeakLight;
        }

        if (playerAuraLight != null && instant)
        {
            auraCooldownBlend = 0f;
            playerAuraLight.color = auraActiveColor;
            playerAuraLight.intensity = defaultAuraIntensity;
        }

        OnChargeChanged?.Invoke(ChargeRatio, false);
    }

    protected virtual void EnterOff(bool instant = false)
    {
        bool wasOn = IsOn;
        CurrentState = FlashlightState.Off;
        stateTimer = cooldownDuration;

        if (weakBlueLight != null && instant)
        {
            weakBlueLight.enabled = true;
            weakBlueLight.intensity = defaultWeakIntensity;
        }

        if (playerAuraLight != null && instant)
        {
            auraCooldownBlend = 1f;
            playerAuraLight.color = auraCooldownColor;
            playerAuraLight.intensity = defaultAuraIntensity * auraCooldownIntensityMultiplier;
        }

        OnChargeChanged?.Invoke(ChargeRatio, true);
        if (wasOn) OnCooldownStarted();
    }

    protected virtual void OnBlinkStarted() { }
    protected virtual void OnCooldownStarted() { }
    protected virtual void OnEmptyTriggered() { }
}
