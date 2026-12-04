using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Кулак бродит за игроком. Свет наносит урон и заставляет закрыть глаз;
/// после того как свет убрали, с задержкой rageDelay включается вторая фаза.
/// </summary>
public class FistEnemy : BaseEnemy
{
    private enum FistState
    {
        Calm,       // Первая фаза
        RageDelay,  // Свет убрали, идёт отсчёт до ярости
        Enraged     // Вторая фаза, быстрее
    }

    [Header("Параметры Кулака")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float normalSpeed = 2f;
    [SerializeField] private float enragedSpeed = 4.2f;

    [Header("Фазы и урон")]
    [Tooltip("Задержка перед переходом во вторую фазу после того, как игрок убрал свет")]
    [SerializeField] private float rageDelay = 3f;

    [Tooltip("Неуязвимость после получения урона — защищает от слишком быстрой смерти")]
    [SerializeField] private float invulnerabilityDuration = 3f;

    [SerializeField] private float shakeDuration = 0.3f;
    [SerializeField] private float shakeMagnitude = 0.06f;

    [Header("Визуал")]
    [SerializeField] private Sprite calmSprite; // fistCalm
    [SerializeField] private Sprite rageSprite; // fistRage
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator animator;

    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Vector3 visualBasePosition;
    private HashSet<string> animatorParams;

    private int currentHealth;
    private FistState state = FistState.Calm;
    private bool wasInLight;
    private bool isCoveringEye;
    private float invulnerableTimer;
    private float rageTimer;
    private float shakeTimer;

    public bool IsCoveringEye => isCoveringEye;
    public bool IsEnraged => state == FistState.Enraged;
    public bool IsInvulnerable => invulnerableTimer > 0f;
    public int CurrentHealth => currentHealth;

    protected override void Awake()
    {
        base.Awake();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (visualRoot == null)
            visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;

        visualBasePosition = visualRoot.localPosition;
        if (spriteRenderer != null) baseColor = spriteRenderer.color;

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
        if (isDead) return;

        // Неуязвимость: мигание + redshift, чтобы игрок видел, что урон не проходит.
        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                bool blink = Mathf.FloorToInt(Mathf.Max(0f, invulnerableTimer) / 0.08f) % 2 == 0;
                spriteRenderer.color = blink ? new Color(1f, 0.45f, 0.35f, 1f) : baseColor;
            }

            if (invulnerableTimer <= 0f && spriteRenderer != null)
                spriteRenderer.color = baseColor;
        }

        // Тряска — заготовка под будущую анимацию злости.
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeMagnitude;
            visualRoot.localPosition = visualBasePosition + new Vector3(offset.x, offset.y, 0f);
            if (shakeTimer <= 0f) visualRoot.localPosition = visualBasePosition;
        }

        if (state == FistState.RageDelay && !wasInLight)
        {
            rageTimer -= Time.deltaTime;
            if (rageTimer <= 0f) EnterEnraged();
        }

        SyncAnimator();
    }

    protected override void HandleLightReaction(bool isInLight)
    {
        if (isInLight && !wasInLight)
        {
            wasInLight = true;
            isCoveringEye = true;
            SetAgentStopped(true);

            if (invulnerableTimer <= 0f)
            {
                TakeDamage(1);
                invulnerableTimer = invulnerabilityDuration;
                shakeTimer = shakeDuration;
                GameEvents.EnemyRepelled();
                SetAnimTrigger("OnHit");
            }
        }
        else if (!isInLight && wasInLight)
        {
            wasInLight = false;
            isCoveringEye = false;

            if (state == FistState.Enraged)
            {
                // Во второй фазе после света сразу возвращаемся к погоне.
                SetAgentStopped(false);
            }
            else
            {
                state = FistState.RageDelay;
                rageTimer = rageDelay;
                SetAgentStopped(true);
            }
        }
    }

    public override void TakeDamage(int damage)
    {
        if (isDead || invulnerableTimer > 0f) return;

        currentHealth -= damage;
        if (currentHealth <= 0) Die();
    }

    private void EnterEnraged()
    {
        state = FistState.Enraged;
        SetAgentSpeed(enragedSpeed);
        SetAgentStopped(false);

        if (spriteRenderer != null && rageSprite != null)
            spriteRenderer.sprite = rageSprite;

        Debug.Log("[FistEnemy] Вторая фаза: кулак разъярён!");
    }

    protected override bool CanMove() =>
        !isCoveringEye && state != FistState.RageDelay && !isDead;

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
