using System;
using UnityEngine;

[CreateAssetMenu(menuName = "DarkVoid/Appearance/Flashlight Visual")]
public sealed class FlashlightVisualDefinition : ScriptableObject
{
    [Tooltip("Постоянный ID оформления, независимый от имени файла и типа фонаря.")]
    [SerializeField] private string visualId;
    [SerializeField] private FlashlightTypeDefinition compatibleType;
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite sideSprite;
    [SerializeField] private Sprite backSprite;
    [SerializeField] private bool hideWhenLookingUp = true;
    [SerializeField] private Vector2 frontOffset = new Vector2(0.25f, 0.36f);
    [Tooltip("Положение справа; для левого взгляда X отражается.")]
    [SerializeField] private Vector2 sideOffset = new Vector2(0.29f, 0.4f);
    [SerializeField] private Vector2 backOffset;
    [Min(0.01f)]
    [SerializeField] private float localScale = 4.1666665f;
    [SerializeField] private int sortingOrderOffset = 1;
    [SerializeField] private int backSortingOrderOffset = -1;

    public string Id => visualId;
    public FlashlightTypeDefinition CompatibleType => compatibleType;
    public Sprite FrontSprite => frontSprite;
    public Sprite SideSprite => sideSprite;
    public Sprite BackSprite => backSprite;
    public bool HideWhenLookingUp => hideWhenLookingUp;
    public Vector2 FrontOffset => frontOffset;
    public Vector2 SideOffset => sideOffset;
    public Vector2 BackOffset => backOffset;
    public float LocalScale => localScale;
    public int SortingOrderOffset => sortingOrderOffset;
    public int BackSortingOrderOffset => backSortingOrderOffset;

    public bool TryValidate(out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(visualId) || compatibleType == null ||
            string.IsNullOrWhiteSpace(compatibleType.Id) || frontSprite == null ||
            sideSprite == null || (!hideWhenLookingUp && backSprite == null) ||
            !CharacterSkinDefinition.PositiveFinite(localScale) ||
            !CharacterSkinDefinition.Finite(frontOffset) ||
            !CharacterSkinDefinition.Finite(sideOffset) ||
            !CharacterSkinDefinition.Finite(backOffset))
        {
            error = $"{name}: проверьте ID, тип, спрайты, масштабы и смещения.";
            return false;
        }
        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(visualId))
            visualId = "flashlight_visual." + Guid.NewGuid().ToString("N");
    }
#endif
}
