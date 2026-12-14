using System;
using UnityEngine;

/// <summary>Идентификатор типа, а НЕ реализация света. Механики подключаются отдельно.</summary>
[CreateAssetMenu(menuName = "DarkVoid/Appearance/Flashlight Type")]
public sealed class FlashlightTypeDefinition : ScriptableObject
{
    [Tooltip("Постоянный ID типа: flashlight.classic, flashlight.smartphone и т.д.")]
    [SerializeField] private string typeId;
    public string Id => typeId;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(typeId))
            typeId = "flashlight." + Guid.NewGuid().ToString("N");
    }
#endif
}
