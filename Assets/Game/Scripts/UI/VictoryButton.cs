using UnityEngine;
using UnityEngine.UI;

/// <summary>Состояния Figma изменяют прозрачность всей кнопки, включая подпись.</summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class VictoryButton : Button
{
    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        CanvasGroup group = GetComponent<CanvasGroup>();
        if (group == null) return;
        switch (state)
        {
            case SelectionState.Highlighted:
                group.alpha = colors.highlightedColor.a;
                break;
            case SelectionState.Selected:
                group.alpha = colors.selectedColor.a;
                break;
            case SelectionState.Pressed:
                group.alpha = colors.pressedColor.a;
                break;
            case SelectionState.Disabled:
                group.alpha = colors.disabledColor.a;
                break;
            default:
                group.alpha = colors.normalColor.a;
                break;
        }
    }
}
