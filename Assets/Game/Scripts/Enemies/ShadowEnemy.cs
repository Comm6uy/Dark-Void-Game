using UnityEngine;

/// <summary>
/// Тень бессмертна, идёт за игроком, пока на неё не смотрят,
/// и сама исчезает через lifetime секунд.
/// </summary>
public class ShadowEnemy : BaseEnemy
{
    [Header("Параметры Тени")]
    [SerializeField] private float speed = 1.8f;
    [SerializeField] private float lifetime = 15f;
    [Tooltip("Плавное исчезновение перед удалением")]
    [SerializeField] private float fadeDuration = 0.5f;

    private float currentLifetime;
    private bool isFrozen;
    private bool isDisappearing;
    private float fadeTimer;
    private Color baseColor;
    private SpriteRenderer spriteRenderer;

    public float RemainingLifetime => currentLifetime;

    protected override void Start()
    {
        base.Start();
        currentLifetime = lifetime;
        SetAgentSpeed(speed);

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
    }

    protected override void Update()
    {
        base.Update();
        if (isDead || IsFrozenByRoom) return;

        if (isDisappearing)
        {
            fadeTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                Color c = baseColor;
                c.a = baseColor.a * Mathf.Clamp01(fadeTimer / Mathf.Max(0.01f, fadeDuration));
                spriteRenderer.color = c;
            }

            if (fadeTimer <= 0f) Destroy(gameObject);
            return;
        }

        currentLifetime -= Time.deltaTime;
        if (currentLifetime <= 0f) BeginDisappear();
    }

    protected override void HandleLightReaction(bool isInLight)
    {
        if (isInLight == isFrozen) return;

        isFrozen = isInLight;
        SetAgentStopped(isFrozen);

        if (isFrozen)
        {
            GameEvents.EnemyRepelled();
            if (!isDisappearing) GameEvents.EnemyOvercome();
        }
    }

    private void BeginDisappear()
    {
        isDisappearing = true;
        fadeTimer = fadeDuration;
        SetAgentStopped(true);
    }

    protected override bool CanMove() => !isFrozen && !isDead && !isDisappearing;

    // Движение делает BaseEnemy.Update(): NavMeshAgent или fallback по сцене.
}
