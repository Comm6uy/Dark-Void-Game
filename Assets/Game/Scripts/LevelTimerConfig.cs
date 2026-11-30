using UnityEngine;

[CreateAssetMenu(fileName = "LevelTimerConfig", menuName = "DarkVoid/Level Timer Config")]
public class LevelTimerConfig : ScriptableObject
{
    [Header("Единый баланс времени для всех уровней")]
    [Tooltip("Усреднённое время на прохождение уровня в секундах (150 сек = 2:30)")]
    public float defaultLevelTime = 150f;

    [Tooltip("За сколько секунд до конца таймер станет красным и начнёт пульсировать")]
    public float warningThreshold = 30f;
}