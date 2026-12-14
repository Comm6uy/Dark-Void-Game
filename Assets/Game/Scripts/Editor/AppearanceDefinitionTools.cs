using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CharacterSkinDefinition))]
public sealed class CharacterSkinDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var skin = (CharacterSkinDefinition)target;
        EditorGUILayout.HelpBox(
            "Назначьте восемь клипов Idle/Walk. Кадры и направления извлекаются автоматически. " +
            "Клипы должны менять только SpriteRenderer.m_Sprite на корне.", MessageType.Info);
        if (GUILayout.Button("Обновить кэш кадров"))
        {
            Undo.RecordObject(skin, "Rebuild skin frames");
            if (skin.RebuildFrameCache(out _)) EditorUtility.SetDirty(skin);
        }
        if (!skin.TryCreateFrameMap(out _, out string error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
    }
}

[CustomEditor(typeof(FlashlightVisualDefinition))]
public sealed class FlashlightVisualDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!((FlashlightVisualDefinition)target).TryValidate(out string error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
        EditorGUILayout.HelpBox(
            "Это оформление, а не механика. Compatible Type должен совпадать с типом " +
            "подключённого фонаря. Local Scale задаётся относительно PlayerVisual.", MessageType.Info);
    }
}

public static class AppearanceDefinitionTools
{
    [MenuItem("DARK VOID/Appearance/Validate Definitions")]
    public static void ValidateAll()
    {
        var ids = new Dictionary<string, UnityEngine.Object>(StringComparer.Ordinal);
        int errors = 0;
        foreach (var skin in FindAll<CharacterSkinDefinition>())
        {
            if (skin.RebuildFrameCache(out string cacheError)) EditorUtility.SetDirty(skin);
            if (cacheError != null) { Debug.LogError(cacheError, skin); errors++; }
            if (!skin.TryCreateFrameMap(out _, out string error))
            { Debug.LogError(error, skin); errors++; }
            CheckId(skin.Id, skin, ids, ref errors);
        }
        foreach (var type in FindAll<FlashlightTypeDefinition>())
            CheckId(type.Id, type, ids, ref errors);
        foreach (var visual in FindAll<FlashlightVisualDefinition>())
        {
            if (!visual.TryValidate(out string error))
            { Debug.LogError(error, visual); errors++; }
            CheckId(visual.Id, visual, ids, ref errors);
        }
        Debug.Log($"[Appearance] Проверка определений завершена. Ошибок: {errors}.");
    }

    private static void CheckId(string id, UnityEngine.Object asset,
        Dictionary<string, UnityEngine.Object> ids, ref int errors)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError($"[Appearance] Пустой ID: {asset.name}", asset);
            errors++;
        }
        else if (ids.TryGetValue(id, out var other))
        {
            Debug.LogError($"[Appearance] Дубликат ID '{id}': " +
                $"{AssetDatabase.GetAssetPath(other)} и {AssetDatabase.GetAssetPath(asset)}", asset);
            errors++;
        }
        else ids.Add(id, asset);
    }

    internal static IEnumerable<T> FindAll<T>() where T : UnityEngine.Object
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) yield return asset;
        }
    }
}

/// <summary>Изменили клип — обновляется кэш использующих его скинов, а не ручные списки.</summary>
public sealed class AppearanceClipPostprocessor : AssetPostprocessor
{
    private static bool rebuildQueued;

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
        string[] moved, string[] movedFrom)
    {
        bool clipChanged = HasClip(imported) || HasClip(deleted) ||
                           HasClip(moved) || HasClip(movedFrom);
        if (!clipChanged || rebuildQueued) return;
        rebuildQueued = true;
        EditorApplication.delayCall += () =>
        {
            rebuildQueued = false;
            foreach (var skin in AppearanceDefinitionTools.FindAll<CharacterSkinDefinition>())
                if (skin.RebuildFrameCache(out _))
                    EditorUtility.SetDirty(skin);
        };
    }

    private static bool HasClip(string[] paths)
    {
        foreach (string path in paths)
            if (path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
