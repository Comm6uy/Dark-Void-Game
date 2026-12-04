using UnityEngine;

// Базовый класс для всех бустеров. BUY — только через магазин на N сессий.
public abstract class BaseBooster : ScriptableObject
{
    [Header("Общее")]
    public string boosterName;

    [Tooltip("Уникальный ID для сохранения купленных сессий")]
    public string boosterId;

    [TextArea] public string description;

    [Header("Магазин")]
    [Min(0)] public int price = 100;

    [Tooltip("На сколько игровых сессий (уровней) хватает одной покупки")]
    [Min(1)] public int sessions = 3;

    [Header("Иконка")]
    [Tooltip("Пока заглушка — арбуз")]
    public Sprite icon;

    // Вызывается при активации бустера
    public abstract void Activate();
}
