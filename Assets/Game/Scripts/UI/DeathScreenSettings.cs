using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName = "DarkVoid/UI/Death Screen Settings")]
public sealed class DeathScreenSettings : ScriptableObject
{
    [Header("Существующие ресурсы")]
    public TMP_FontAsset inkfree;
    public Font quoteSourceFont;
    public Sprite panelFrame;
    public Sprite buttonFrame;
    public Sprite adIcon;
    public Texture2D televisionNoise;
    public Texture2D[] horizontalNoise;
    public Shader interferenceShader;

    [Header("Последовательность (~10.8 секунды по умолчанию)")]
    [Min(0f)] public float blackoutFade = 1.3f;
    [Min(0f)] public float blackHold = 0.6f;
    [Min(0f)] public float staticFadeIn = 0.35f;
    [Min(0f)] public float staticHold = 1f;
    [Min(0f)] public float quoteFadeIn = 0.45f;
    [Min(0f)] public float quoteHold = 2.2f;
    [Min(0f)] public float staticFadeOut = 0.65f;
    [Min(0f)] public float transitionHold = 0.45f;
    [Min(0f)] public float firstLineFadeIn = 0.8f;
    [Min(0f)] public float firstLineHold = 0.7f;
    [Min(0f)] public float secondLineFadeIn = 0.8f;
    [Min(0f)] public float secondLineHold = 0.7f;
    [Min(0f)] public float panelFadeIn = 0.8f;
    [Min(0f)] public float returnToGameFade = 0.25f;

    [Header("Помехи (анимация работает при timeScale = 0)")]
    [Range(1f, 30f)] public float televisionFramesPerSecond = 18f;
    [Range(1f, 20f)] public float horizontalFramesPerSecond = 8f;
    [Range(0f, 0.4f)] public float horizontalOpacity = 0.12f;

    [Header("Реклама")]
    public string reviveRewardId = "darkvoid_revive";
    [Tooltip("Защита от запроса, который не открыл рекламу и не прислал ошибку.")]
    [Min(1f)] public float adOpenTimeout = 12f;
}
