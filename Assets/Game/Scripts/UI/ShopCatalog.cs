using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShopCategory { Flashlights, Skins, Characters, Boosters }
public enum ShopItemState { NotOwnedAffordable, NotOwnedUnaffordable, Owned, Equipped }

/// <summary>Только отображаемые оценки. Не являются настройками игрового света.</summary>
[Serializable]
public sealed class ShopDisplayStats
{
    [SerializeField, Range(1, 5)] private int radius = 2;
    [SerializeField, Range(1, 5)] private int range = 2;
    [SerializeField, Range(1, 5)] private int surroundingVisibility = 2;
    [SerializeField, Range(1, 5)] private int energy = 3;
    [SerializeField, Range(1, 5)] private int rechargeSpeed = 2;

    public int Get(int index)
    {
        switch (index)
        {
            case 0: return Mathf.Clamp(radius, 1, 5);
            case 1: return Mathf.Clamp(range, 1, 5);
            case 2: return Mathf.Clamp(surroundingVisibility, 1, 5);
            case 3: return Mathf.Clamp(energy, 1, 5);
            case 4: return Mathf.Clamp(rechargeSpeed, 1, 5);
            default: throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}

[Serializable]
public sealed class ShopProduct
{
    [Tooltip("Постоянный ID товара; не менять после подключения сохранений.")]
    [SerializeField] private string id;
    [SerializeField] private ShopCategory category;
    [SerializeField] private string title;
    [SerializeField, TextArea(3, 6)] private string description;
    [SerializeField, Min(0)] private int price;
    [Tooltip("Полная рисованная иконка из UI/Кнопки, включая все лучи.")]
    [SerializeField] private Texture2D icon;
    [Header("Портрет персонажа (не влияет на игровую внешность)")]
    [Tooltip("Необязательно: отдельный портрет. Без него используется Icon с Portrait UV.")]
    [SerializeField] private Sprite portrait;
    [SerializeField] private Rect portraitUV = new Rect(0f, 0f, 1f, 1f);
    [SerializeField] private ShopDisplayStats stats = new ShopDisplayStats();
    [Tooltip("Первый вид предмета. Несколько кадров — анимация, не разные ракурсы.")]
    [SerializeField] private Sprite[] previewFront;
    [Tooltip("Второй ракурс. Оставить пустым для одного анимированного вида.")]
    [SerializeField] private Sprite[] previewSide;
    [SerializeField, Range(1f, 20f)] private float previewFramesPerSecond = 5f;
    [Tooltip("Размер всего спрайта (включая прозрачные поля), в единицах UI.")]
    [SerializeField, Range(48f, 260f)] private float previewSize = 160f;
    [SerializeField, TextArea(1, 3)] private string unavailableMessage = "Механика пока недоступна";
    [Header("Существующие определения. Ссылки сами по себе не подключают механику.")]
    [SerializeField] private FlashlightTypeDefinition flashlightType;
    [SerializeField] private FlashlightVisualDefinition flashlightVisual;
    [SerializeField] private CharacterSkinDefinition characterSkin;

    public string Id => id;
    public ShopCategory Category => category;
    public string Title => title;
    public string Description => description;
    public int Price => Mathf.Max(0, price);
    public Texture2D Icon => category == ShopCategory.Characters && portrait != null ? portrait.texture : icon;
    public Rect IconUV
    {
        get
        {
            if (category != ShopCategory.Characters) return new Rect(0f, 0f, 1f, 1f);
            if (portrait == null) return portraitUV;
            Rect rect = portrait.rect;
            return new Rect(rect.x / portrait.texture.width, rect.y / portrait.texture.height,
                rect.width / portrait.texture.width, rect.height / portrait.texture.height);
        }
    }
    public ShopDisplayStats Stats => stats;
    public Sprite[] PreviewFront => previewFront;
    public Sprite[] PreviewSide => previewSide;
    public float PreviewFramesPerSecond => Mathf.Clamp(previewFramesPerSecond, 1f, 20f);
    public float PreviewSize => Mathf.Clamp(previewSize, 48f, 260f);
    public string UnavailableMessage => string.IsNullOrWhiteSpace(unavailableMessage)
        ? "Механика пока недоступна" : unavailableMessage;
    public FlashlightTypeDefinition FlashlightType => flashlightType;
    public FlashlightVisualDefinition FlashlightVisual => flashlightVisual;
    public CharacterSkinDefinition CharacterSkin => characterSkin;

    public static ShopItemState GetState(bool owned, bool equipped, int price, int balance)
    {
        if (equipped) return ShopItemState.Equipped;
        if (owned) return ShopItemState.Owned;
        return balance >= price ? ShopItemState.NotOwnedAffordable : ShopItemState.NotOwnedUnaffordable;
    }
}

/// <summary>Общий каталог магазина. Ни владения, ни баланса, ни состояния забега здесь нет.</summary>
[CreateAssetMenu(menuName = "DarkVoid/Shop/Catalog")]
public sealed class ShopCatalog : ScriptableObject
{
    [SerializeField] private Texture2D coinIcon;
    [SerializeField] private string starterFlashlightId = "flashlight.classic";
    [SerializeField] private string starterCharacterId = "character.classic";
    [SerializeField] private List<ShopProduct> products = new List<ShopProduct>();

    public Texture2D CoinIcon => coinIcon;
    public string StarterFlashlightId => starterFlashlightId;
    public string StarterCharacterId => starterCharacterId;
    public string GetStarterId(ShopCategory category) => category == ShopCategory.Flashlights
        ? starterFlashlightId : category == ShopCategory.Characters ? starterCharacterId : null;
    public IReadOnlyList<ShopProduct> Products => products;

    public ShopProduct Find(string id)
    {
        if (products != null)
            foreach (ShopProduct product in products)
                if (product != null && product.Id == id) return product;
        return null;
    }

    public bool TryValidate(out string error)
    {
        error = null;
        if (coinIcon == null) error = name + ": не назначен Coin Icon (Texture2D).";
        else if (products == null || products.Count == 0) error = name + ": список Products пуст.";
        else if (string.IsNullOrWhiteSpace(starterFlashlightId)) error = name + ": пустой Starter Flashlight Id.";
        else
        {
            var ids = new HashSet<string>();
            foreach (ShopProduct product in products)
            {
                if (product == null) error = name + ": пустой элемент Products.";
                else if (string.IsNullOrWhiteSpace(product.Id)) error = product.Title + ": пустой Id.";
                else if (!ids.Add(product.Id)) error = name + ": повторяющийся Id " + product.Id;
                else if (string.IsNullOrWhiteSpace(product.Title)) error = product.Id + ": пустой Title.";
                else if (product.Icon == null) error = product.Id + ": не назначен Icon (Texture2D).";
                else if (product.Category == ShopCategory.Characters &&
                    (product.CharacterSkin == null || product.IconUV.width <= 0f || product.IconUV.height <= 0f))
                    error = product.Id + ": назначьте Character Skin и корректный Portrait UV.";
                if (error != null) break;
                if (product.Category == ShopCategory.Characters)
                {
                    if (!ValidFrames(product.PreviewFront, true))
                        error = product.Id + ": назначьте фронтальное превью персонажа.";
                    if (error != null) break;
                }
                if (product.Category != ShopCategory.Flashlights) continue;
                if (product.Stats == null) error = product.Id + ": отсутствует Stats.";
                else if (!ValidFrames(product.PreviewFront, true))
                    error = product.Id + ": пустой Preview Front или отсутствует один из его Sprite.";
                else if (!ValidFrames(product.PreviewSide, false))
                    error = product.Id + ": отсутствует один из Sprite в Preview Side.";
                if (error != null) break;
            }
            ShopProduct starter = Find(starterFlashlightId);
            if (error == null && (starter == null || starter.Category != ShopCategory.Flashlights ||
                starter.FlashlightType == null || starter.FlashlightVisual == null ||
                starter.FlashlightVisual.CompatibleType != starter.FlashlightType))
                error = "Стартовый фонарь должен ссылаться на совместимые существующие Type/Visual.";
            ShopProduct character = Find(starterCharacterId);
            if (error == null && (character == null || character.Category != ShopCategory.Characters ||
                character.Price != 0 || character.CharacterSkin == null))
                error = "Стартовый персонаж должен быть бесплатным и ссылаться на Character Skin.";
        }
        return error == null;
    }

    private static bool ValidFrames(Sprite[] frames, bool required)
    {
        if (frames == null || frames.Length == 0) return !required;
        foreach (Sprite frame in frames)
            if (frame == null) return false;
        return true;
    }
}
