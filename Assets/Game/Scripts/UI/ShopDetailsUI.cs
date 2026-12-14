using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Одна авторская карточка в Hierarchy; код меняет только её содержимое.</summary>
public sealed class ShopDetailsUI : MonoBehaviour
{
    [SerializeField] private TMP_Text title, description, equipped, actionLabel, unavailable, comparison;
    [SerializeField] private ShopComparisonGraphic[] bars;
    [SerializeField] private Button action, back;

    public Button BackButton => back;

    public bool TryValidate(out string error)
    {
        error = null;
        if (title == null || description == null || equipped == null || actionLabel == null ||
            unavailable == null || comparison == null || action == null || back == null)
            error = name + ": назначьте тексты и кнопки карточки в Inspector.";
        else if (bars == null || bars.Length != 5)
            error = name + ": нужны пять сравнительных шкал.";
        else
            foreach (ShopComparisonGraphic bar in bars)
                if (bar == null) error = name + ": отсутствует ссылка на шкалу.";
        return error == null;
    }

    public void Show(ShopProduct product, ShopProduct baseline, ShopItemState state)
    {
        title.text = product.Title;
        description.text = product.Description;
        bool isEquipped = state == ShopItemState.Equipped;
        for (int i = 0; i < bars.Length; i++)
            bars[i].SetValues(baseline.Stats.Get(i), product.Stats.Get(i));
        comparison.text = isEquipped ? "" : "Сравнение: " + baseline.Title;
        equipped.gameObject.SetActive(isEquipped);
        action.gameObject.SetActive(!isEquipped);
        // Пока нет готовых механик и инвентаря — никаких обработчиков покупки/экипировки.
        action.interactable = false;
        actionLabel.text = state == ShopItemState.Owned ? "Экипировать" : product.Price + " M";
        unavailable.text = isEquipped ? "" : product.UnavailableMessage +
            (state == ShopItemState.NotOwnedUnaffordable ? "\nНедостаточно монет" : "");
    }
}
