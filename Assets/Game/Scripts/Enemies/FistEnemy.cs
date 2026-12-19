using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Кулак бродит за игроком. Урон наносится только после непрерывного
/// воздействия света MainFlashlightLight в течение damageExposureTime.
/// После урона закрывает глаз и ждёт, пока игрок уберёт свет; только после этого
/// начинается отсчёт 4-10 секунд стояния, затем кулак переходит во вторую фазу.
/// </summary>
public class FistEnemy : BaseEnemy
{
    private enum FistState
    {
        Calm,       // Первая фаза
        Enraged     // Вторая фаза, быстрее
    }

    [Header("Параметры Кулака")]
    [SerializeField] private int maxHealth = 2;
    [SerializeField] private float normalSpeed = 2f;
    [SerializeField] private float enragedSpeed = 4.2f;

    [Header("Урон от света")]
    [Tooltip("Сколько секунд подряд нужно светить, чтобы нанести 1 урон. Защищает от 'махания' фонариком.")]
    [SerializeField] private float damageExposureTime = 0.7f;

    [Tooltip("Минимальное время, на которое кулак закрывает глаз после урона")]
    [SerializeField] private float minStunDuration = 4f;

    [Tooltip("Максимальное время, на которое кулак закрывает глаз после урона")]
    [SerializeField] private float maxStunDuration = 10f;

    [Tooltip("Небольшая отсрочка после ярости, чтобы не умереть в том же кадре, если свет всё ещё направлен")]
    [SerializeField] private float enrageGraceTime = 0.4f;

    [SerializeField] private float shakeDuration = 0.3f;
    [SerializeField] private float shakeMagnitude = 0.06f;

    [Header("Визуал")]
    [SerializeField] private Sprite calmSprite;
    [SerializeField] private Sprite rageSprite;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator animator;

    private SpriteRenderer spriteRenderer;
    private Vector3 visualBasePosition;
    private bool canShakeVisual;
    private HashSet<string> animatorParams;

    private int currentHealth;
    private FistState state = FistState.Calm;
    private bool wasInLight;
    private bool isCoveringEye;

    private float lightExposure;
    private bool pendingEnrage;
    private bool awaitingLightRelease; // после урона ждём, пока игрок уберёт свет
    private float stunTimer;
    private float enrageGraceTimer;
    private float shakeTimer;

    public bool IsCoveringEye => isCoveringEye;
    public bool IsEnraged => state == FistState.Enraged;
    public bool IsInvulnerable => awaitingLightRelease || stunTimer > 0f || enrageGraceTimer > 0f;
    public int CurrentHealth => currentHealth;

    protected override void Awake()
    {
        base.Awake();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (visualRoot == null)
            visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;

        canShakeVisual = visualRoot != null && visualRoot != transform;
        if (canShakeVisual)
            visualBasePosition = visualRoot.localPosition;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animatorParams = new HashSet<string>();
            foreach (AnimatorControllerParameter p in animator.parameters)
                animatorParams.Add(p.name);
        }
    }

    protected override void Start()
    {
        base.Start();
        currentHealth = maxHealth;
        SetAgentSpeed(normalSpeed);

        if (spriteRenderer != null && calmSprite != null)
            spriteRenderer.sprite = calmSprite;

        SyncAnimator();
    }

    protected override void Update()
    {
        base.Update();
        if (isDead || IsFrozenByRoom) return;

        // Стояние 4-10 секунд начинается только после того, как свет убран.
        // Красного подсвечивания больше нет.
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                stunTimer = 0f;
                lightExposure = 0f;

                if (pendingEnrage)
                {
                    pendingEnrage = false;
                    EnterEnraged();
                }
                else
                {
                    isCoveringEye = false;
                    SetAgentStopped(false);
                }
            }
        }

        if (enrageGraceTimer > 0f)
            enrageGraceTimer = Mathf.Max(0f, enrageGraceTimer - Time.deltaTime);

        if (canShakeVisual && shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeMagnitude;
            visualRoot.localPosition = visualBasePosition + new Vector3(offset.x, offset.y, 0f);
            if (shakeTimer <= 0f) visualRoot.localPosition = visualBasePosition;
        }

        SyncAnimator();
    }

    protected override void HandleLightReaction(bool isInLight)
    {
        if (isDead) return;

        if (isInLight)
        {
            if (!wasInLight)
            {
                wasInLight = true;
                lightExposure = 0f;
            }

            isCoveringEye = true;
            SetAgentStopped(true);

            if (!IsInvulnerable)
            {
                lightExposure += Time.deltaTime;

                if (lightExposure >= damageExposureTime)
                {
                    TakeDamage(1);
                    lightExposure = 0f;
                    if (isDead) return;

                    // Пока свет направлен — просто закрывает глаз и ждёт.
                    awaitingLightRelease = true;
                    stunTimer = 0f;
                    shakeTimer = shakeDuration;
                    GameEvents.EnemyRepelled();
                    GameEvents.EnemyOvercome();
                    SetAnimTrigger("OnHit");

                    if (!IsEnraged) pendingEnrage = true;
                }
            }
        }
        else if (wasInLight)
        {
            wasInLight = false;
            lightExposure = 0f;

            if (pendingEnrage)
            {
                if (awaitingLightRelease)
                {
                    // Свет ушёл — запускаем отсчёт 4-10 секунд стояния.
                    awaitingLightRelease = false;
                    stunTimer = Random.Range(minStunDuration, maxStunDuration);
                }
                // Иначе таймер уже идёт — продолжаем стоять.
            }
            else
            {
                isCoveringEye = false;
                SetAgentStopped(false);
            }
        }
    }

    public override void TakeDamage(int damage)
    {
        if (isDead || IsInvulnerable) return;

        currentHealth -= damage;
        if (currentHealth <= 0) Die();
    }

    private void EnterEnraged()
    {
        if (isDead) return;

        state = FistState.Enraged;
        stunTimer = 0f;
        awaitingLightRelease = false;
        enrageGraceTimer = enrageGraceTime;
        lightExposure = 0f;
        isCoveringEye = false;
        SetAgentSpeed(enragedSpeed);
        SetAgentStopped(false);

        if (spriteRenderer != null && rageSprite != null)
            spriteRenderer.sprite = rageSprite;

        Debug.Log("[FistEnemy] Вторая фаза: кулак разъярён (после полученного урона)!");
    }

    protected override bool CanMove() => !isCoveringEye && !isDead;

    private void SyncAnimator()
    {
        SetAnimBool("IsCoveringEye", isCoveringEye);
        SetAnimBool("IsInvulnerable", IsInvulnerable);
        SetAnimBool("IsEnraged", IsEnraged);
    }

    private void SetAnimBool(string name, bool value)
    {
        if (animator != null && animatorParams != null && animatorParams.Contains(name))
            animator.SetBool(name, value);
    }

    private void SetAnimTrigger(string name)
    {
        if (animator != null && animatorParams != null && animatorParams.Contains(name))
            animator.SetTrigger(name);
    }
}
