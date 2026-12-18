using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Одна авторская карточка в Hierarchy; код меняет только её содержимое.</summary>
public sealed class ShopDetailsUI : MonoBehaviour
{
    [SerializeField] private TMP_Text title, description, equipped, actionLabel, unavailable, comparison;
    [SerializeField] private ShopComparisonGraphic[] bars;
    [SerializeField] private GameObject statLabels;
    [SerializeField] private Button action, back;
    [Header("Общее оформление действия для всех режимов")]
    [SerializeField] private Graphic actionFrame;
    [SerializeField] private Color availableTint = Color.white;
    [SerializeField] private Color unavailableTint = new Color(0.48f, 0.48f, 0.48f);

    public Button BackButton => back;
    public Button ActionButton => action;

    public bool TryValidate(out string error)
    {
        error = null;
        if (title == null || description == null || equipped == null || actionLabel == null ||
            unavailable == null || comparison == null || action == null || back == null ||
            actionFrame == null || statLabels == null)
            error = name + ": назначьте тексты и кнопки карточки в Inspector.";
        else if (bars == null || bars.Length != 5)
            error = name + ": нужны пять сравнительных шкал.";
        else
            foreach (ShopComparisonGraphic bar in bars)
                if (bar == null) error = name + ": отсутствует ссылка на шкалу.";
        return error == null;
    }

    public void Show(ShopProduct product, ShopProduct baseline, ShopItemState state,
        bool allowPurchase = false, bool allowEquip = false)
    {
        title.text = product.Title;
        description.text = product.Description;
        bool isEquipped = state == ShopItemState.Equipped;
        bool isOwned = state == ShopItemState.Owned;
        bool showPrice = !isOwned && !isEquipped;
        // Состояние данных и разрешение действия независимы: хватает монет
        // не означает, что покупка неготового предмета разрешена.
        bool canAct = (isOwned && allowEquip) ||
            (state == ShopItemState.NotOwnedAffordable && allowPurchase);
        Color tint = canAct ? availableTint : unavailableTint;
        bool showStats = product.Category == ShopCategory.Flashlights;
        statLabels.SetActive(showStats);
        for (int i = 0; i < bars.Length; i++)
        {
            bars[i].gameObject.SetActive(showStats);
            if (showStats) bars[i].SetValues(baseline.Stats.Get(i), product.Stats.Get(i));
        }
        comparison.gameObject.SetActive(showStats);
        comparison.text = !showStats || isEquipped ? "" : "Сравнение: " + baseline.Title;
        equipped.gameObject.SetActive(isEquipped);
        action.gameObject.SetActive(!isEquipped);
        action.interactable = canAct;
        actionFrame.color = actionLabel.color = tint;
        equipped.color = unavailableTint;
        actionLabel.text = isOwned ? "Экипировать" : showPrice ? product.Price + " M" : "";
        unavailable.text = state == ShopItemState.NotOwnedUnaffordable ? "Недостаточно монет" : "";
    }
}
