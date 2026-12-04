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
    [Tooltip("Скорость, используемая если NavMeshAgent отсутствует, выключен или вне навимеша")]
    [SerializeField] protected float fallbackMoveSpeed = 2f;

    protected Transform player;
    protected NavMeshAgent agent;
    protected bool isDead = false;

    /// <summary>Освещён ли враг в текущем кадре (кэш, чтобы не делать несколько рейкастов).</summary>
    protected bool inLight;

    private float pathTimer;

    public bool IsInLight => inLight;
    public bool IsDead => isDead;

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
        if (isDead) return;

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
        else
        {
            // Навимеш не собран — всё равно идем за игроком напрямую.
            MoveTowardsPlayer(fallbackMoveSpeed);
        }
    }

    /// <summary>Прямое движение к игроку (Рука и аварийный режим для остальных).</summary>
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
        GameEvents.EnemyKilled();

        // Враг уничтожается. Спавн новых врагов делается отдельным Spawner'ом.
        Destroy(gameObject);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;
        if (other.CompareTag(playerTag))
            GameManager.Instance?.GameOver();
    }
}
