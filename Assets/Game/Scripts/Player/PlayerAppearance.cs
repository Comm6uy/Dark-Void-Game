using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Применяет только внешность. Не выбирает и не изменяет механику фонаря.</summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class PlayerAppearance : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private HeldFlashlightVisual heldFlashlight;
    [Header("Общий шаблон анимаций (не менять при выборе скина)")]
    [SerializeField] private RuntimeAnimatorController baseController;
    [SerializeField] private CharacterSkinDefinition baseSkin;
    [SerializeField] private FlashlightVisualDefinition fallbackFlashlightVisual;
    [Header("Выбранная внешность")]
    [SerializeField] private CharacterSkinDefinition characterSkin;
    [SerializeField] private FlashlightVisualDefinition flashlightVisual;
    [Tooltip("Тип фактически подключённой механики. Это поле само по себе НЕ меняет свет.")]
    [SerializeField] private FlashlightTypeDefinition equippedFlashlightType;

    private CharacterSkinDefinition appliedSkin;
    private FlashlightVisualDefinition appliedVisual;
    private Dictionary<Sprite, CharacterFacing> appliedFrames;
    private AnimatorOverrideController ownedController;
    private bool pendingApply;

    public CharacterSkinDefinition CurrentSkin => appliedSkin;
    public FlashlightVisualDefinition CurrentFlashlightVisual => appliedVisual;
    public FlashlightTypeDefinition EquippedFlashlightType => equippedFlashlightType;

    private void Awake()
    {
        if (TryApplyAppearance(characterSkin, flashlightVisual, out string error)) return;
        Debug.LogWarning("[PlayerAppearance] " + error + " Пробуем базовый комплект.", this);
        if (!TryApplyAppearance(baseSkin, fallbackFlashlightVisual, out string fallbackError))
            Debug.LogError("[PlayerAppearance] Базовый комплект не настроен: " + fallbackError, this);
    }

    private void Update()
    {
        if (!pendingApply) return;
        pendingApply = false;
        ApplySelected();
    }

    private void ApplySelected()
    {
        if (!TryApplyAppearance(characterSkin, flashlightVisual, out string error))
            Debug.LogWarning("[PlayerAppearance] " + error + " Прежняя внешность сохранена.", this);
    }

    public bool TryApplyCharacterSkin(CharacterSkinDefinition skin, out string error)
    {
        return TryApplyAppearance(skin, appliedVisual != null ? appliedVisual : flashlightVisual, out error);
    }

    public bool TryApplyFlashlightVisual(FlashlightVisualDefinition visual, out string error)
    {
        return TryApplyAppearance(appliedSkin != null ? appliedSkin : characterSkin, visual, out error);
    }

    public bool TryApplyAppearance(CharacterSkinDefinition skin,
        FlashlightVisualDefinition visual, out string error)
    {
        return TryApply(skin, equippedFlashlightType, visual, out error);
    }

    /// <summary>
    /// Точка подключения будущей системы экипировки: она отдельно подключает механику,
    /// а здесь атомарно сообщает её тип и оформление. Сам метод свет не переключает.
    /// </summary>
    public bool TryApplyFlashlightPresentation(FlashlightTypeDefinition connectedType,
        FlashlightVisualDefinition visual, out string error)
    {
        return TryApply(appliedSkin != null ? appliedSkin : characterSkin,
            connectedType, visual, out error);
    }

    private bool TryApply(CharacterSkinDefinition skin, FlashlightTypeDefinition connectedType,
        FlashlightVisualDefinition visual, out string error)
    {
        error = null;
        if (visualRoot == null || playerAnimator == null || playerRenderer == null ||
            heldFlashlight == null || !heldFlashlight.HasRenderers ||
            baseController == null || baseSkin == null || skin == null || visual == null)
        {
            error = "Не назначены ссылки или определения.";
            return false;
        }
        if (!skin.TryCreateFrameMap(out var frames, out error) ||
            !baseSkin.TryCreateFrameMap(out _, out error) || !visual.TryValidate(out error))
            return false;
        if (connectedType == null || visual.CompatibleType != connectedType)
        {
            error = "Оформление несовместимо с подключённым типом фонаря.";
            return false;
        }
        if (!CharacterSkinDefinition.PositiveFinite(visual.LocalScale * skin.HeldScaleMultiplier) ||
            !CharacterSkinDefinition.Finite(visual.FrontOffset + skin.FrontHandCorrection) ||
            !CharacterSkinDefinition.Finite(visual.SideOffset + skin.SideHandCorrection) ||
            !CharacterSkinDefinition.Finite(visual.BackOffset + skin.BackHandCorrection))
        {
            error = "Переполнение итогового масштаба или положения предмета.";
            return false;
        }

        AnimationClip[] originals = baseSkin.GetClips();
        AnimationClip[] replacements = skin.GetClips();
        var controllerClips = new HashSet<AnimationClip>(baseController.animationClips);
        var uniqueOriginals = new HashSet<AnimationClip>();
        for (int i = 0; i < originals.Length; i++)
        {
            if (!controllerClips.Contains(originals[i]) || !uniqueOriginals.Add(originals[i]))
            {
                error = "Базовый шаблон должен содержать восемь отдельных клипов общего контроллера.";
                return false;
            }
        }

        // Всё проверяем до изменения Animator, кадра и предмета в руках.
        AnimatorOverrideController nextOwned = null;
        RuntimeAnimatorController nextController = baseController;
        try
        {
            if (skin != baseSkin)
            {
                nextOwned = new AnimatorOverrideController(baseController);
                nextOwned.name = skin.Id + " (runtime)";
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                for (int i = 0; i < originals.Length; i++)
                    overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(originals[i], replacements[i]));
                nextOwned.ApplyOverrides(overrides);
                nextController = nextOwned;
            }
        }
        catch (Exception exception)
        {
            if (nextOwned != null) Destroy(nextOwned);
            error = "Не удалось подготовить анимации: " + exception.Message;
            return false;
        }

        Sprite nextSprite = playerRenderer.sprite;
        if (nextSprite == null || !frames.ContainsKey(nextSprite))
        {
            CharacterFacing facing = CharacterFacing.Down;
            if (appliedFrames != null && nextSprite != null)
                appliedFrames.TryGetValue(nextSprite, out facing);
            nextSprite = skin.GetFirstFrame(facing);
        }

        AnimatorOverrideController previousOwned = ownedController;
        // Одинаковая базовая state machine сохраняет параметры и состояние без Rebind.
        if (playerAnimator.runtimeAnimatorController != nextController)
            playerAnimator.runtimeAnimatorController = nextController;
        playerRenderer.sprite = nextSprite;
        visualRoot.localScale = new Vector3(skin.VisualScale, skin.VisualScale, 1f);
        heldFlashlight.Configure(skin, visual, frames);
        ownedController = nextOwned;
        appliedSkin = characterSkin = skin;
        appliedVisual = flashlightVisual = visual;
        equippedFlashlightType = connectedType;
        appliedFrames = frames;
        if (previousOwned != null) Destroy(previousOwned);
        return true;
    }

    private void OnValidate()
    {
        // В редакторе меняем только выбор. Во время игры применяем на основном потоке.
        pendingApply = Application.isPlaying;
    }

    private void OnDestroy()
    {
        if (ownedController != null) Destroy(ownedController);
    }
}
