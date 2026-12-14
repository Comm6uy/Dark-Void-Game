using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Только предмет в руке: следует фактически отображаемому кадру персонажа.
/// Не управляет светом, зарядом, вводом или движением.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class HeldFlashlightVisual : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private SpriteRenderer heldRenderer;
    private CharacterSkinDefinition skin;
    private FlashlightVisualDefinition visual;
    private Dictionary<Sprite, CharacterFacing> frames;

    public bool HasRenderers => playerRenderer != null && heldRenderer != null;

    public void Configure(CharacterSkinDefinition characterSkin, FlashlightVisualDefinition flashlightVisual,
        Dictionary<Sprite, CharacterFacing> frameMap)
    {
        skin = characterSkin;
        visual = flashlightVisual;
        frames = frameMap;
        float scale = visual.LocalScale * skin.HeldScaleMultiplier;
        transform.localScale = new Vector3(scale, scale, 1f);
        UpdateVisual();
    }

    private void OnEnable()
    {
        UpdateVisual();
    }

    private void LateUpdate()
    {
        // После наведения фонаря и обновления анимаций, в том числе в Idle.
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (!HasRenderers || skin == null || visual == null || frames == null) return;

        // Blend Tree сам выбирает видимый кадр на границе направлений.
        // Не пытаемся повторять его выбор отдельными угловыми порогами.
        Sprite bodySprite = playerRenderer.sprite;
        if (bodySprite == null || !frames.TryGetValue(bodySprite, out CharacterFacing facing))
        {
            heldRenderer.enabled = false;
            return;
        }

        bool lookingUp = facing == CharacterFacing.Up;
        bool lookingLeft = facing == CharacterFacing.Left;
        bool vertical = facing == CharacterFacing.Down || lookingUp;
        if (!vertical && playerRenderer.flipX)
            lookingLeft = !lookingLeft;

        Sprite sprite = lookingUp ? visual.BackSprite :
            vertical ? visual.FrontSprite : visual.SideSprite;
        Vector2 offset = lookingUp ? visual.BackOffset + skin.BackHandCorrection :
            vertical ? visual.FrontOffset + skin.FrontHandCorrection :
            visual.SideOffset + skin.SideHandCorrection;
        if (!vertical && lookingLeft) offset.x = -offset.x;

        heldRenderer.sprite = sprite;
        heldRenderer.flipX = !vertical && lookingLeft;
        heldRenderer.color = playerRenderer.color;
        heldRenderer.sortingLayerID = playerRenderer.sortingLayerID;
        heldRenderer.sortingOrder = playerRenderer.sortingOrder +
            (lookingUp ? visual.BackSortingOrderOffset : visual.SortingOrderOffset);
        heldRenderer.enabled = playerRenderer.enabled &&
            !(lookingUp && visual.HideWhenLookingUp) && sprite != null;
        transform.localPosition = new Vector3(offset.x, offset.y, 0f);
    }

    private void OnDisable()
    {
        if (heldRenderer != null)
            heldRenderer.enabled = false;
    }
}
