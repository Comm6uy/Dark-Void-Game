using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Кулак бродит за игроком. Урон наносится только после непрерывного
/// воздействия света MainFlashlightLight в течение damageExposureTime.
/// Вторая фаза включается ТОЛЬКО после реально полученного урона,
/// а не по таймеру и не по одному факту попадания в луч.
/// </summary>
public class FistEnemy : BaseEnemy
{
    private enum FistState
    {
        Calm,       // Первая фаза
        Enraged     // Вторая фаза, быстрее
    }

    [Header("Параметры Кулака")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float normalSpeed = 2f;
    [SerializeField] private float enragedSpeed = 4.2f;

    [Header("Урон от света")]
    [Tooltip("Сколько секунд подряд нужно светить, чтобы нанести 1 урон. Защищает от 'махания' фонариком.")]
    [SerializeField] private float damageExposureTime = 0.7f;

    [Tooltip("Неуязвимость после получения урона")]
    [SerializeField] private float invulnerabilityDuration = 3f;

    [SerializeField] private float shakeDuration = 0.3f;
    [SerializeField] private float shakeMagnitude = 0.06f;

    [Header("Визуал")]
    [SerializeField] private Sprite calmSprite; // Кулак/1.png
    [SerializeField] private Sprite rageSprite; // Кулак/3.png
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator animator;

    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Vector3 visualBasePosition;
    private bool canShakeVisual;
    private HashSet<string> animatorParams;

    private int currentHealth;
    private FistState state = FistState.Calm;
    private bool wasInLight;
    private bool isCoveringEye;

    private float lightExposure;       // сколько подряд секунд враг под светом
    private bool pendingEnrage;        // урон был — после ухода света включаем ярость

    private float invulnerableTimer;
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

        // Трясти можно только дочерний объект с визуалом, но не корень врага.
        canShakeVisual = visualRoot != null && visualRoot != transform;
        if (canShakeVisual)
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

        // Неуязвимость: мигание + красный оттенок.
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
                // Новое попадание в луч: сбрасываем счётчик, чтобы быстрое махание не наносило урон.
                wasInLight = true;
                lightExposure = 0f;
            }

            isCoveringEye = true;
            SetAgentStopped(true);

            if (invulnerableTimer <= 0f)
                lightExposure += Time.deltaTime;
            
            if (invulnerableTimer <= 0f && lightExposure >= damageExposureTime)
            {
                TakeDamage(1);
                lightExposure = 0f;
                if (isDead) return;

                invulnerableTimer = invulnerabilityDuration;
                shakeTimer = shakeDuration;
                GameEvents.EnemyRepelled();
                SetAnimTrigger("OnHit");

                if (!IsEnraged) pendingEnrage = true;
            }
        }
        else if (wasInLight)
        {
            wasInLight = false;
            lightExposure = 0f;
            isCoveringEye = false;

            if (pendingEnrage)
            {
                pendingEnrage = false;
                EnterEnraged();
            }
            else
            {
                SetAgentStopped(false);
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
        if (isDead) return;

        state = FistState.Enraged;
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
