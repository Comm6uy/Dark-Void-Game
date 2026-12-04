using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кнопки экрана смерти уже привязаны в Inspector (m_OnClick → GameManager).
/// Раньше здесь ещё добавлялись AddListener — из-за этого один клик
/// вызывал RestartLevel/BackToMenu ДВА раза и сцена грузилась повторно.
/// </summary>
public class DeathScreen : MonoBehaviour
{
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
}
