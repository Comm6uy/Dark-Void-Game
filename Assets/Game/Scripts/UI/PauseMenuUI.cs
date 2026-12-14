using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YG;

/// <summary>
/// Окно ручной паузы. Не меняет правила завершения попытки и не снимает паузу YG2.
/// Должно находиться на активном объекте вне скрываемого PausePanel.
/// </summary>
[DefaultExecutionOrder(1000)]
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject deathScreen;
    [SerializeField] private GameObject victoryScreen;

    private readonly List<Behaviour> suspendedBehaviours = new List<Behaviour>();
    private readonly List<ActionState> suspendedActions = new List<ActionState>();
    private readonly List<AnimatorState> suspendedAnimators = new List<AnimatorState>();

    private struct ActionState
    {
        public PlayerInput owner;
        public InputAction action;
    }

    private struct AnimatorState
    {
        public Animator animator;
        public float speed;
    }

    private bool started;
    private bool manualPause;
    private bool gameplaySuspended;
    private bool hasSavedState;
    private bool runEnded;
    private bool isLeaving;
    private float savedTimeScale;
    private bool savedAudioPause;
    private bool savedCursorVisible;
    private CursorLockMode savedCursorLock;

    private bool ExternalPause => YG2.isPauseGame || YG2.nowAdsShow;
    private bool EndScreenVisible =>
        (deathScreen != null && deathScreen.activeInHierarchy) ||
        (victoryScreen != null && victoryScreen.activeInHierarchy);

    private void Awake()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void OnEnable()
    {
        YG2.onPauseGame += HandlePlatformPause;
        GameEvents.OnPlayerDied += HandleRunEnded;
        GameEvents.OnPlayerRevived += HandlePlayerRevived;
        GameEvents.OnLevelCompleted += HandleLevelCompleted;
    }

    private void Start()
    {
        // PlayerMovement.Start должен успеть получить Animator до отмены Input Actions.
        started = true;
        if (gameManager == null)
            gameManager = GameManager.Instance;
        SynchronizeGameplay();
    }

    private void LateUpdate()
    {
        if (!runEnded && EndScreenVisible)
            HandleRunEnded();

        if (manualPause)
            PauseGameYG.SetState(0f, true, true, CursorLockMode.None);
        else
            RestoreManualState();

        SynchronizeGameplay();
        if (pauseButton != null)
            pauseButton.interactable = !manualPause && !runEnded && !isLeaving &&
                                       !ExternalPause && Time.timeScale > 0f;
    }

    public void Open()
    {
        if (!started || pausePanel == null || gameManager == null ||
            manualPause || runEnded || EndScreenVisible || isLeaving ||
            ExternalPause || Time.timeScale <= 0f)
            return;

        savedTimeScale = Time.timeScale;
        savedAudioPause = AudioListener.pause;
        savedCursorVisible = Cursor.visible;
        savedCursorLock = Cursor.lockState;
        hasSavedState = true;
        manualPause = true;

        PauseGameYG.SetState(0f, true, true, CursorLockMode.None);
        SuspendGameplay();
        pausePanel.SetActive(true);
        if (pauseButton != null)
            pauseButton.interactable = false;
        if (closeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        if (!manualPause || isLeaving) return;
        manualPause = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        RestoreManualState();
        SynchronizeGameplay();
        if (pauseButton != null && !ExternalPause && !runEnded && Time.timeScale > 0f)
        {
            pauseButton.interactable = true;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(pauseButton.gameObject);
        }
    }

    public void RestartLevel()
    {
        if (!CanLeave()) return;
        Close();
        isLeaving = true;
        gameManager.RestartLevel();
    }

    public void BackToMenu()
    {
        if (!CanLeave()) return;
        Close();
        isLeaving = true;
        gameManager.BackToMenu();
    }

    public void BackToLevels()
    {
        if (!CanLeave()) return;
        LevelSelectUI.RequestOpenOnNextMenu();
        BackToMenu();
    }

    private bool CanLeave()
    {
        return manualPause && !runEnded && !EndScreenVisible &&
               !isLeaving && !ExternalPause && gameManager != null;
    }

    private void RestoreManualState()
    {
        if (!hasSavedState) return;

        // onPauseGame вызывается до создания/удаления помощника YG2.
        // Если помощник ещё не создан, откладываем восстановление.
        if (ExternalPause && PauseGameYG.inst == null) return;

        PauseGameYG.SetState(runEnded ? 0f : savedTimeScale, savedAudioPause,
            savedCursorVisible, savedCursorLock);
        if (ExternalPause)
            Time.timeScale = 0f;
        hasSavedState = false;
    }

    private void HandlePlatformPause(bool paused)
    {
        if (started && paused)
            SuspendGameplay();
        // Возобновление — в LateUpdate, после PauseGameYG.PauseDisabled().
    }

    private void HandleLevelCompleted(int levelId)
    {
        HandleRunEnded();
    }

    private void HandleRunEnded()
    {
        if (runEnded) return;
        runEnded = true;
        manualPause = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        RestoreManualState();
        SynchronizeGameplay();
        // Если попытка завершилась во время паузы YG2, её снятие тоже
        // должно восстановить 0, а не время ещё активного уровня.
        PauseGameYG.SetState(0f, savedAudioPause, savedCursorVisible, savedCursorLock);
        Time.timeScale = 0f;
        if (pauseButton != null)
            pauseButton.interactable = false;
    }

    private void HandlePlayerRevived()
    {
        runEnded = false;
        manualPause = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        PauseGameYG.SetState(1f, savedAudioPause, savedCursorVisible, savedCursorLock);
        if (ExternalPause) Time.timeScale = 0f;
        SynchronizeGameplay();
    }

    private void SynchronizeGameplay()
    {
        if (manualPause || ExternalPause || runEnded)
            SuspendGameplay();
        else
            RestoreGameplay();
    }

    private void SuspendGameplay()
    {
        if (gameplaySuspended) return;
        gameplaySuspended = true;
        if (!hasSavedState)
        {
            savedAudioPause = AudioListener.pause;
            savedCursorVisible = Cursor.visible;
            savedCursorLock = Cursor.lockState;
        }

        // Не выключаем PlayerInput целиком: карта UI и EventSystem остаются активны.
        // Отмена Move происходит до выключения PlayerMovement и сбрасывает старый ввод.
        foreach (PlayerInput input in FindObjectsByType<PlayerInput>(
                     FindObjectsInactive.Include))
        {
            if (input.gameObject.scene != gameObject.scene ||
                !input.isActiveAndEnabled || input.actions == null)
                continue;
            InputActionMap map = input.actions.FindActionMap("Player", false);
            if (map == null) continue;
            foreach (InputAction action in map.actions)
            {
                if (!action.enabled) continue;
                suspendedActions.Add(new ActionState { owner = input, action = action });
                action.Disable();
            }
        }

        foreach (Behaviour behaviour in FindObjectsByType<Behaviour>(
                     FindObjectsInactive.Include))
        {
            if (behaviour.gameObject.scene != gameObject.scene || !behaviour.enabled)
                continue;

            bool gameplay = behaviour is PlayerMovement || behaviour is PlayerInteractor ||
                            behaviour is FlashlightFollow || behaviour is BaseFlashlight ||
                            behaviour is BaseEnemy || behaviour is EnemySpawner ||
                            behaviour is YandexSDKTest;
            bool actorAnimator = behaviour is Animator &&
                                 (behaviour.GetComponentInParent<PlayerMovement>() != null ||
                                  behaviour.GetComponentInParent<BaseEnemy>() != null);
            if (actorAnimator)
            {
                Animator animator = (Animator)behaviour;
                suspendedAnimators.Add(new AnimatorState { animator = animator, speed = animator.speed });
                // Не выключаем Animator: это могло бы сбросить его текущее состояние.
                animator.speed = 0f;
                continue;
            }
            if (!gameplay) continue;
            suspendedBehaviours.Add(behaviour);
            behaviour.enabled = false;
        }
    }

    private void RestoreGameplay()
    {
        if (!gameplaySuspended) return;
        foreach (Behaviour behaviour in suspendedBehaviours)
            if (behaviour != null)
                behaviour.enabled = true;
        suspendedBehaviours.Clear();

        foreach (AnimatorState state in suspendedAnimators)
            if (state.animator != null)
                state.animator.speed = state.speed;
        suspendedAnimators.Clear();

        foreach (ActionState state in suspendedActions)
            if (state.owner != null && state.owner.isActiveAndEnabled)
                state.action.Enable();
        suspendedActions.Clear();
        gameplaySuspended = false;
    }

    private void OnDisable()
    {
        YG2.onPauseGame -= HandlePlatformPause;
        GameEvents.OnPlayerDied -= HandleRunEnded;
        GameEvents.OnPlayerRevived -= HandlePlayerRevived;
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
        manualPause = false;
        if (pausePanel != null)
            pausePanel.SetActive(false);
        RestoreManualState();
        RestoreGameplay();
    }
}
