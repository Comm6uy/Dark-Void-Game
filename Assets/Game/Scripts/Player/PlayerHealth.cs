using System;
using UnityEngine;

/// <summary>
/// Хп игрока. Враг, коснувшийся игрока, наносит 1 урон и удаляется,
/// поэтому один и тот же враг не может бить несколько раз.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [SerializeField] private int maxHealth = 3;
    [Tooltip("Короткая защита, чтобы несколько врагов не сняли все хп в одном кадре")]
    [SerializeField] private float invulnerabilityTime = 0.6f;

    private int currentHealth;
    private float invulnerableTimer;

    public event Action<int, int> OnHealthChanged;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsInvulnerable => invulnerableTimer > 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        currentHealth = Mathf.Max(1, maxHealth);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (invulnerableTimer > 0f)
            invulnerableTimer = Mathf.Max(0f, invulnerableTimer - Time.deltaTime);
    }

    /// <summary>Возвращает true, если урон действительно был нанесён.</summary>
    public bool TakeDamage(int amount, GameObject source)
    {
        if (currentHealth <= 0 || invulnerableTimer > 0f) return false;

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, amount));
        invulnerableTimer = invulnerabilityTime;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"[PlayerHealth] Получено урона от {source?.name}. Осталось хп: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
            GameManager.Instance?.GameOver();

        return true;
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || currentHealth <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        currentHealth = Mathf.Max(1, maxHealth);
        invulnerableTimer = 0f;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Продолжение той же попытки, без сброса объектов или экономики.</summary>
    public bool ReviveFull()
    {
        if (currentHealth > 0) return false;
        currentHealth = Mathf.Max(1, maxHealth);
        // Игровые, а не реальные секунды: реклама/пауза не съедают защиту.
        invulnerableTimer = 2f;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        return true;
    }
}
