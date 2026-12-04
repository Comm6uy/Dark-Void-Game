using UnityEngine;

/// <summary>
/// Рука тянется к игроку со всего экрана, игнорируя стены.
/// 1 жизнь: стоит попасть в луч фонарика — умирает.
/// </summary>
public class HandEnemy : BaseEnemy
{
    [Header("Параметры Руки")]
    [SerializeField] private float speed = 2.5f;

    protected override void Awake()
    {
        base.Awake();

        // Руке всё равно на препятствия: навигатор выключаем и включаем
        // прямое движение. Это единственный враг, который идёт сквозь стены.
        ignoreObstacles = true;
        if (agent != null) agent.enabled = false;
        fallbackMoveSpeed = speed;
    }

    protected override void HandleLightReaction(bool isInLight)
    {
        if (isInLight && !isDead)
        {
            GameEvents.EnemyRepelled();
            Die();
        }
    }

    protected override bool CanMove() => !isDead && !inLight;

    // Движение делает BaseEnemy.Update() через MoveTowardsPlayer().
    protected override void UpdateMovement() { }
}
