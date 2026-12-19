using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YG;

/// <summary>Две страницы по 15 слотов. Доступность сцен не заменяет прогресс игрока.</summary>
public class LevelSelectUI : MonoBehaviour
{
    private const int LevelsPerPage = 15;
    private const int PageCount = 2;

    [Serializable]
    private class LevelSlot
    {
        public Button button;
        public TMP_Text number;
    }

    [Serializable]
    private class LevelScene
    {
        public int levelNumber;
        public string sceneName;
        public bool available;
    }

    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Button playButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button previousPageButton;
    [SerializeField] private Button nextPageButton;
    [SerializeField] private LevelSlot[] slots = new LevelSlot[LevelsPerPage];
    [Tooltip("Добавьте привязку и включите Available, когда сцена уровня будет готова и включена в сборку.")]
    [SerializeField] private LevelScene[] availableLevels =
    {
        new LevelScene { levelNumber = 1, sceneName = "Game", available = true }
    };

    private static bool openOnNextMenu;
    private UnityAction[] slotHandlers;
    private int currentPage;
    private bool isLoading;

    public static void RequestOpenOnNextMenu(bool requested = true)
    {
        // Одноразовый запрос UI, не сохранение прогресса и не выбор игрового уровня.
        openOnNextMenu = requested;
    }

    private void Awake()
    {
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);

        slotHandlers = new UnityAction[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            int slotIndex = i;
            slotHandlers[i] = () => SelectSlot(slotIndex);
            if (slots[i] != null && slots[i].button != null)
                slots[i].button.onClick.AddListener(slotHandlers[i]);
        }
    }

    public void OpenIfRequested()
    {
        if (!openOnNextMenu) return;
        openOnNextMenu = false;
        Open();
    }

    public void Open()
    {
        if (isLoading || levelSelectPanel == null) return;
        currentPage = 0;
        if (menuPanel != null)
            menuPanel.SetActive(false);
        levelSelectPanel.SetActive(true);
        RefreshPage();
    }

    public void Close()
    {
        if (isLoading) return;
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
        if (menuPanel != null)
            menuPanel.SetActive(true);
        SelectButton(playButton);
    }

    public void PreviousPage()
    {
        if (isLoading || currentPage <= 0) return;
        currentPage--;
        RefreshPage();
    }

    public void NextPage()
    {
        if (isLoading || currentPage >= PageCount - 1) return;
        currentPage++;
        RefreshPage();
    }

    private void RefreshPage()
    {
        previousPageButton.gameObject.SetActive(currentPage > 0);
        nextPageButton.gameObject.SetActive(currentPage < PageCount - 1);
        Button firstAvailable = null;
        for (int i = 0; i < slots.Length; i++)
        {
            LevelSlot slot = slots[i];
            if (slot == null) continue;
            int levelNumber = currentPage * LevelsPerPage + i + 1;
            if (slot.number != null)
                slot.number.text = levelNumber.ToString();
            if (slot.button == null) continue;
            slot.button.interactable = !isLoading && IsAvailable(FindLevel(levelNumber));
            if (firstAvailable == null && slot.button.interactable)
                firstAvailable = slot.button;
        }
        SelectButton(firstAvailable != null ? firstAvailable :
            (previousPageButton.gameObject.activeSelf ? previousPageButton : closeButton));
    }

    private LevelScene FindLevel(int number)
    {
        foreach (LevelScene level in availableLevels)
            if (level != null && level.levelNumber == number)
                return level;
        return null;
    }

    private static bool IsAvailable(LevelScene level)
    {
        return level != null && level.available && !string.IsNullOrWhiteSpace(level.sceneName) &&
               Application.CanStreamedLevelBeLoaded(level.sceneName);
    }

    private void SelectSlot(int slotIndex)
    {
        if (isLoading || slotIndex < 0 || slotIndex >= LevelsPerPage ||
            levelSelectPanel == null || !levelSelectPanel.activeInHierarchy ||
            YG2.isPauseGame || YG2.nowAdsShow)
            return;

        LevelScene level = FindLevel(currentPage * LevelsPerPage + slotIndex + 1);
        if (!IsAvailable(level)) return;
        isLoading = true;
        try
        {
            SceneManager.LoadScene(level.sceneName);
        }
        catch (Exception exception)
        {
            isLoading = false;
            RefreshPage();
            Debug.LogException(exception, this);
        }
    }

    private static void SelectButton(Button button)
    {
        if (EventSystem.current != null && button != null && button.isActiveAndEnabled)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void OnDestroy()
    {
        if (slotHandlers == null) return;
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] != null && slots[i].button != null)
                slots[i].button.onClick.RemoveListener(slotHandlers[i]);
    }
}
