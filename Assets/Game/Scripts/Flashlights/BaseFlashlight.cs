using UnityEngine;
using UnityEngine.Rendering.Universal;
using System;

public class BaseFlashlight : MonoBehaviour
{
    public enum FlashlightState
    {
        Active,     // Светит стабильно
        Blinking,   // Мигает перед перезарядкой
        Cooldown    // На перезарядке (работает только сумеречное зрение)
    }

    [Header("Таймеры фонарика")]
    [Tooltip("Сколько секунд фонарик светит (N)")]
    [SerializeField] protected float activeDuration = 12f;

    [Tooltip("За сколько секунд до конца начинает мигать")]
    [SerializeField] protected float blinkWarningTime = 3f;

    [Tooltip("Сколько секунд длится перезарядка / КД (M)")]
    [SerializeField] protected float cooldownDuration = 5f;

    [Header("Источники света")]
    [SerializeField] protected Light2D mainLight;        // Основной свет (защищает от монстров)
    [SerializeField] protected Light2D weakBlueLight;    // Сумеречное зрение / темновая адаптация
    [SerializeField] protected Light2D playerAuraLight;  // Аура вокруг игрока (360°)

    [Header("Настройки ауры игрока (360°)")]
    [SerializeField] protected Color auraActiveColor = Color.white; // #FFFFFF
    [SerializeField] protected Color auraCooldownColor = new Color(0.10f, 0.20f, 0.45f, 1f); // #1A3373
    [Range(0.1f, 1f)]
    [Tooltip("Множитель яркости ауры во время перезарядки (1 = яркость не меняется)")]
    [SerializeField] protected float auraCooldownIntensityMultiplier = 0.85f;

    [Header("Настройки мигания")]
    [SerializeField] protected float blinkSpeed = 18f;
    [SerializeField] protected float minBlinkIntensityMultiplier = 0.25f;

    [Header("Плавность перехода (темновая адаптация)")]
    [Tooltip("За сколько секунд гаснет основной фонарик")]
    [SerializeField] protected float mainFadeOutDuration = 0.3f;

    [Tooltip("За сколько секунд разгорается основной фонарик после КД")]
    [SerializeField] protected float mainFadeInDuration = 0.25f;

    [Tooltip("За сколько секунд глаза привыкают к темноте (синий конус и синяя аура)")]
    [SerializeField] protected float darkAdaptationFadeInDuration = 0.9f;

    [Tooltip("За сколько секунд возвращается обычный свет после КД")]
    [SerializeField] protected float darkAdaptationFadeOutDuration = 0.25f;

    [Tooltip("Если галочка снята, сумеречное зрение плавно появляется только во время КД")]
    [SerializeField] protected bool alwaysShowWeakLight = false;
    
    [Tooltip("Если включено — на 00:00 фонарик гаснет сразу. Если выключено — досвечивает остаток заряда и больше не перезаряжается.")]
    [SerializeField] protected bool turnOffImmediatelyOnTimeExpired = false;

    public bool CanRecharge { get; protected set; } = true;

    public FlashlightState CurrentState { get; protected set; } = FlashlightState.Active;

    // Для LightDetector: защита от монстров пропадает сразу при входе в КД
    public bool IsOn => CurrentState == FlashlightState.Active || CurrentState == FlashlightState.Blinking;

    private bool isUnlimitedEnergyActive = false;
    public bool IsUnlimitedEnergyActive
    {
        get => isUnlimitedEnergyActive;
        set
        {
            isUnlimitedEnergyActive = value;
            if (isUnlimitedEnergyActive && CurrentState == FlashlightState.Cooldown && CanRecharge)
            {
                EnterActiveState(instant: false);
            }
        }
    }

    public Action<float, bool> OnChargeChanged;

    protected float stateTimer;
    protected float defaultMainIntensity = 1f;
    protected float defaultWeakIntensity = 0.4f;
    protected float defaultAuraIntensity = 0.5f;

    private float auraCooldownBlend = 0f; // 0 = белый (Active), 1 = тёмно-синий (Cooldown)

    protected virtual void Awake()
    {
        if (mainLight != null)
            defaultMainIntensity = mainLight.intensity;

        if (weakBlueLight != null)
            defaultWeakIntensity = weakBlueLight.intensity;

        if (playerAuraLight != null)
            defaultAuraIntensity = playerAuraLight.intensity;
    }

    protected virtual void Start()
    {
        EnterActiveState(instant: true);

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

        if (turnOffImmediatelyOnTimeExpired && CurrentState != FlashlightState.Cooldown)
        {
            EnterCooldownState();
        }
    }

    protected virtual void Update()
    {
        switch (CurrentState)
        {
            case FlashlightState.Active:
                HandleActiveState();
                break;

            case FlashlightState.Blinking:
                HandleBlinkingState();
                break;

            case FlashlightState.Cooldown:
                HandleCooldownState();
                break;
        }

        UpdateLightTransitions();
    }

    private void HandleActiveState()
    {
        if (!IsUnlimitedEnergyActive)
            stateTimer -= Time.deltaTime;

        OnChargeChanged?.Invoke(Mathf.Clamp01(stateTimer / activeDuration), false);

        if (stateTimer <= blinkWarningTime && stateTimer > 0f)
        {
            CurrentState = FlashlightState.Blinking;
            OnBlinkStarted();
        }
        else if (stateTimer <= 0f)
        {
            EnterCooldownState();
        }
    }

    private void HandleBlinkingState()
    {
        if (!IsUnlimitedEnergyActive)
        {
            stateTimer -= Time.deltaTime;
        }
        else
        {
            CurrentState = FlashlightState.Active;
            return;
        }

        if (mainLight != null)
        {
            float flicker = Mathf.PingPong(Time.time * blinkSpeed, 1f);
            mainLight.intensity = Mathf.Lerp(
                defaultMainIntensity * minBlinkIntensityMultiplier,
                defaultMainIntensity,
                flicker
            );
        }

        OnChargeChanged?.Invoke(Mathf.Clamp01(stateTimer / activeDuration), false);

        if (stateTimer <= 0f)
        {
            EnterCooldownState();
        }
    }

    private void HandleCooldownState()
    {
        if (!CanRecharge)
        {
            OnChargeChanged?.Invoke(0f, true);
            return;
        }

        stateTimer -= Time.deltaTime;

        float rechargeProgress = 1f - Mathf.Clamp01(stateTimer / cooldownDuration);
        OnChargeChanged?.Invoke(rechargeProgress, true);

        if (stateTimer <= 0f)
        {
            EnterActiveState(instant: false);
        }
    }

    private void UpdateLightTransitions()
    {
        // 1. Плавное затухание / разгорание основного фонарика
        if (mainLight != null)
        {
            if (CurrentState == FlashlightState.Active)
            {
                if (!mainLight.enabled) mainLight.enabled = true;

                float speed = defaultMainIntensity / Mathf.Max(0.01f, mainFadeInDuration);
                mainLight.intensity = Mathf.MoveTowards(mainLight.intensity, defaultMainIntensity, speed * Time.deltaTime);
            }
            else if (CurrentState == FlashlightState.Cooldown && mainLight.enabled)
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

        // 2. Плавное проявление / затухание сумеречного зрения (синий конус)
        if (weakBlueLight != null)
        {
            float targetWeak = (CurrentState == FlashlightState.Cooldown || alwaysShowWeakLight)
                ? defaultWeakIntensity
                : 0f;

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

        // 3. Плавная смена цвета и яркости 360° ауры игрока
        if (playerAuraLight != null)
        {
            float targetBlend = (CurrentState == FlashlightState.Cooldown) ? 1f : 0f;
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

    protected virtual void EnterActiveState(bool instant = false)
    {
        CurrentState = FlashlightState.Active;
        stateTimer = activeDuration;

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

        OnChargeChanged?.Invoke(1f, false);
    }

    protected virtual void EnterCooldownState()
    {
        CurrentState = FlashlightState.Cooldown;
        stateTimer = cooldownDuration;

        if (weakBlueLight != null)
            weakBlueLight.enabled = true;

        OnChargeChanged?.Invoke(0f, true);
        OnCooldownStarted();
    }

    protected virtual void OnBlinkStarted() { }
    protected virtual void OnCooldownStarted() { }
}