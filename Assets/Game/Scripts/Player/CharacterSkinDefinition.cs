using System;
using System.Collections.Generic;
using UnityEngine;

public enum CharacterFacing { Down, Up, Left, Right }

[CreateAssetMenu(menuName = "DarkVoid/Appearance/Character Skin")]
public sealed class CharacterSkinDefinition : ScriptableObject
{
    [Serializable]
    private sealed class DirectionClips
    {
        public AnimationClip idle;
        public AnimationClip walk;
        [SerializeField, HideInInspector] private Sprite[] frames = Array.Empty<Sprite>();

        public Sprite[] Frames => frames;

#if UNITY_EDITOR
        public bool Rebuild(out string error)
        {
            error = null;
            var result = new List<Sprite>();
            foreach (AnimationClip clip in new[] { idle, walk })
            {
                if (clip == null) { error = "Не назначены Idle/Walk."; break; }
                var bindings = UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(clip);
                if (bindings.Length != 1 || bindings[0].type != typeof(SpriteRenderer) ||
                    bindings[0].propertyName != "m_Sprite" || bindings[0].path != "" ||
                    UnityEditor.AnimationUtility.GetCurveBindings(clip).Length != 0 ||
                    UnityEditor.AnimationUtility.GetAnimationEvents(clip).Length != 0)
                {
                    error = $"{clip.name}: ожидается только m_Sprite на корне, без событий и других кривых.";
                    break;
                }
                var keys = UnityEditor.AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                if (keys.Length == 0) { error = $"{clip.name}: нет кадров."; break; }
                foreach (var key in keys)
                {
                    if (!(key.value is Sprite sprite))
                    {
                        error = $"{clip.name}: пустой/неверный кадр.";
                        break;
                    }
                    if (!result.Contains(sprite)) result.Add(sprite);
                }
                if (error != null) break;
            }
            Sprite[] updated = error == null ? result.ToArray() : Array.Empty<Sprite>();
            bool changed = frames == null || frames.Length != updated.Length;
            if (!changed)
                for (int i = 0; i < frames.Length; i++)
                    if (frames[i] != updated[i]) { changed = true; break; }
            if (changed) frames = updated;
            return changed;
        }
#endif
    }

    [Tooltip("Постоянный ID для будущего магазина. После публикации не менять.")]
    [SerializeField] private string skinId;
    [SerializeField] private DirectionClips down = new DirectionClips();
    [SerializeField] private DirectionClips up = new DirectionClips();
    [SerializeField] private DirectionClips left = new DirectionClips();
    [SerializeField] private DirectionClips right = new DirectionClips();
    [Min(0.01f)]
    [SerializeField] private float visualScale = 0.85f;
    [Header("Поправки под руки этого персонажа (добавляются к настройкам фонаря)")]
    [SerializeField] private Vector2 frontHandCorrection;
    [SerializeField] private Vector2 sideHandCorrection;
    [SerializeField] private Vector2 backHandCorrection;
    [Min(0.01f)]
    [SerializeField] private float heldScaleMultiplier = 1f;

    public string Id => skinId;
    public float VisualScale => visualScale;
    public Vector2 FrontHandCorrection => frontHandCorrection;
    public Vector2 SideHandCorrection => sideHandCorrection;
    public Vector2 BackHandCorrection => backHandCorrection;
    public float HeldScaleMultiplier => heldScaleMultiplier;
    public Sprite InitialSprite => down.Frames.Length > 0 ? down.Frames[0] : null;

    public AnimationClip[] GetClips()
    {
        return new[] { down.idle, down.walk, up.idle, up.walk,
            left.idle, left.walk, right.idle, right.walk };
    }

    public bool TryCreateFrameMap(out Dictionary<Sprite, CharacterFacing> map, out string error)
    {
        map = new Dictionary<Sprite, CharacterFacing>();
        error = null;
        if (string.IsNullOrWhiteSpace(skinId) || !PositiveFinite(visualScale) ||
            !PositiveFinite(heldScaleMultiplier) ||
            !Finite(frontHandCorrection) || !Finite(sideHandCorrection) || !Finite(backHandCorrection))
        {
            error = $"{name}: неверный ID, масштаб или смещение.";
            return false;
        }
        var directions = new[] { down, up, left, right };
        for (int i = 0; i < directions.Length; i++)
        {
            DirectionClips clips = directions[i];
            if (clips == null || clips.idle == null || clips.walk == null ||
                clips.Frames == null || clips.Frames.Length == 0)
            {
                error = $"{name}: заполните клипы и обновите кэш кадров для {(CharacterFacing)i}.";
                return false;
            }
            foreach (Sprite frame in clips.Frames)
            {
                if (frame == null || (map.TryGetValue(frame, out CharacterFacing facing) &&
                                      facing != (CharacterFacing)i))
                {
                    error = $"{name}: пустой кадр или один спрайт назначен разным направлениям.";
                    return false;
                }
                map[frame] = (CharacterFacing)i;
            }
        }
        return true;
    }

    public Sprite GetFirstFrame(CharacterFacing facing)
    {
        var clips = facing == CharacterFacing.Down ? down :
            facing == CharacterFacing.Up ? up : facing == CharacterFacing.Left ? left : right;
        return clips.Frames[0];
    }

    internal static bool PositiveFinite(float value)
    {
        return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    internal static bool Finite(Vector2 value)
    {
        return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
               !float.IsNaN(value.y) && !float.IsInfinity(value.y);
    }

#if UNITY_EDITOR
    [NonSerialized] private bool rebuildQueued;

    public bool RebuildFrameCache(out string error)
    {
        error = null;
        bool changed = false;
        foreach (var clips in new[] { down, up, left, right })
        {
            if (clips == null) { error = "Отсутствует группа направлений."; continue; }
            changed |= clips.Rebuild(out string clipError);
            if (clipError != null) error = clipError;
        }
        return changed;
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(skinId))
            skinId = "character." + Guid.NewGuid().ToString("N");
        // OnValidate может приходить с потока импорта. AnimationUtility — только
        // на следующем редакторском тике, не на потоке десериализации.
        if (rebuildQueued) return;
        rebuildQueued = true;
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            rebuildQueued = false;
            if (RebuildFrameCache(out _)) UnityEditor.EditorUtility.SetDirty(this);
        };
    }
#endif
}
