using System;

public static class GameEvents
{
    // События игры
    public static event Action OnEnemyRepelled;
    public static event Action OnEnemyKilled;
    // Одно успешное действие для статистики забега. Старые события заданий
    // сохраняют свою семантику (Рука сообщает и Repelled, и Killed).
    public static event Action OnEnemyOvercome;
    public static event Action OnPlayerDied;
    public static event Action OnPlayerRevived;
    public static event Action<int> OnLevelCompleted;
    public static event Action<int> OnCoinsCollected;

    // Методы для вызова событий
    public static void EnemyRepelled() => OnEnemyRepelled?.Invoke();
    public static void EnemyKilled() => OnEnemyKilled?.Invoke();
    public static void EnemyOvercome() => OnEnemyOvercome?.Invoke();
    public static void PlayerDied() => OnPlayerDied?.Invoke();
    public static void PlayerRevived() => OnPlayerRevived?.Invoke();
    public static void LevelCompleted(int levelId) => OnLevelCompleted?.Invoke(levelId);
    public static void CoinsCollected(int amount) => OnCoinsCollected?.Invoke(amount);
}
