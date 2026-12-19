using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Collider2D))]
public abstract class BaseEnemy : MonoBehaviour
{
    [Header("Базовые параметры")]
    [SerializeField] protected string playerTag = "Player";
    [SerializeField] protected LightDetector lightDetector;
    [SerializeField] protected float pathUpdateInterval = 0.15f;

    [Header("Движение без навимеша")]
    [Tooltip("Скорость прямого движения (только для Руки, которая игнорирует препятствия)")]
    [SerializeField] protected float fallbackMoveSpeed = 2f;

    [Tooltip("Игнорировать стены и предметы. Включать ТОЛЬКО для Руки!")]
    [SerializeField] protected bool ignoreObstacles = false;

    protected Transform player;
    protected NavMeshAgent agent;
    protected bool isDead = false;

    /// <summary>Освещён ли враг в текущем кадре (кэш, чтобы не делать несколько рейкастов).</summary>
    protected bool inLight;

    // Пока игрок в комнате, враги стоят и не реагируют на свет.
    private bool frozenByRoom;

    private float pathTimer;
    private float lastBindAttempt = -10f;

    public bool IsInLight => inLight;
    public bool IsDead => isDead;
    public bool IsFrozenByRoom => frozenByRoom;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }

        if (lightDetector == null)
            lightDetector = GetComponent<LightDetector>();
    }

    protected virtual void Start()
    {
        FindPlayer();

        // Префабы приходят с выключенным агентом (иначе Unity ругается до печки навимеша).
        if (agent != null && !agent.enabled && !ignoreObstacles)
            agent.enabled = true;

        if (!ignoreObstacles) TryBindToNavMesh();
    }

    /// <summary>Привязать агента к навимешу (после рантайм-печки он мог не привязаться).</summary>
    protected void TryBindToNavMesh()
    {
        if (agent == null || !agent.enabled || agent.isOnNavMesh) return;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 25f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            Debug.Log($"[BaseEnemy] {name} привязан к навимешу.");
        }
        else
        {
            Debug.LogWarning($"[BaseEnemy] {name} вне навимеша — стоит на месте, чтобы не идти сквозь стены.");
        }
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag(playerTag);
        if (p == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) p = movement.gameObject;
        }

        if (p != null) player = p.transform;
    }

    protected virtual void Update()
    {
        // В том числе пауза первого кадра новой сцены под переходом победы:
        // HandleLightReaction может уничтожить Руку даже при deltaTime == 0.
        if (isDead || Time.timeScale <= 0f) return;

        bool freeze = RoomZone.IsPlayerInRoom;
        if (freeze != frozenByRoom)
        {
            frozenByRoom = freeze;
            // Снимаем заморозку только если враг и сам должен стоять (например, кулак закрыл глаз).
            SetAgentStopped(freeze || !CanMove());
        }

        if (freeze) return;

        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }

        inLight = lightDetector != null && lightDetector.IsInLight();
        HandleLightReaction(inLight);

        if (isDead || !CanMove()) return;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            pathTimer -= Time.deltaTime;
            if (pathTimer <= 0f)
            {
                UpdateMovement();
                pathTimer = pathUpdateInterval;
            }
        }
        else if (ignoreObstacles)
        {
            // Только Рука идёт напрямую и игнорирует стены — так задумано.
            MoveTowardsPlayer(fallbackMoveSpeed);
        }
        else if (Time.time - lastBindAttempt > 1f)
        {
            // Обычные враги НЕ идут сквозь стены: пытаемся перепривязаться, иначе стоим.
            lastBindAttempt = Time.time;
            TryBindToNavMesh();
        }
    }

    /// <summary>Прямое движение к игроку (только для Руки).</summary>
    protected void MoveTowardsPlayer(float speed)
    {
        if (player == null) return;
        transform.position = Vector3.MoveTowards(
            transform.position,
            player.position,
            speed * Time.deltaTime
        );
    }

    protected void SetAgentStopped(bool stopped)
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = stopped;
    }

    protected void SetAgentSpeed(float speed)
    {
        if (agent != null) agent.speed = speed;
        fallbackMoveSpeed = speed;
    }

    // Эти методы переопределяются каждым конкретным врагом
    protected abstract void HandleLightReaction(bool isInLight);
    protected abstract bool CanMove();

    protected virtual void UpdateMovement()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh && player != null)
            agent.SetDestination(player.position);
    }

    public virtual void TakeDamage(int damage) { }

    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;

        // Сразу убираем агента и объект из симуляции, чтобы до конца кадра
        // его не могло перетащить Warp'ом при перепечке навимеша.
        SetAgentStopped(true);
        if (agent != null) agent.enabled = false;
        gameObject.SetActive(false);

        GameEvents.EnemyKilled();
        GameEvents.EnemyOvercome();

        // Враг уничтожается. Спавн новых врагов делается отдельным Spawner'ом.
        Destroy(gameObject);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead || !other.CompareTag(playerTag)) return;

        PlayerHealth health = PlayerHealth.Instance;
        if (health == null)
        {
            // На всякий случай: если компонент хп не назначен, сохраняем старое поведение.
            GameManager.Instance?.GameOver();
            return;
        }

        if (health.TakeDamage(1, gameObject))
        {
            // Урон наносится один раз: враг, который коснулся игрока, удаляется.
            RemoveAfterHit();
        }
    }

    /// <summary>Удалить врага после контакта с игроком, без зачёта в убийства.</summary>
    public void RemoveAfterHit()
    {
        if (isDead) return;

        isDead = true;
        SetAgentStopped(true);
        if (agent != null) agent.enabled = false;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Destroy(gameObject);
    }
}
