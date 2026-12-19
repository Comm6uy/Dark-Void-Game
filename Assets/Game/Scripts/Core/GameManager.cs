using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Экран смерти")]
    [SerializeField] private GameObject deathScreen;
    [Header("Экран победы")]
    [SerializeField] private GameObject victoryScreen;
    [Tooltip("Номер текущего уровня для сохранения и достижений")]
    [SerializeField] private int currentLevelId = 1;
    [Tooltip("Имя сцены следующего уровня (оставьте пустым, чтобы грузить следующую по Build Index)")]
    [SerializeField] private string nextSceneName = "";

    [Header("Таймер уровня")]
    [Tooltip("Общий конфиг времени для всех уровней")]
    [SerializeField] private LevelTimerConfig timerConfig;

    [Tooltip("Включите, если именно этому уровню нужно нестандартное время")]
    [SerializeField] private bool useCustomLevelTime = false;
    [SerializeField] private float customLevelTime = 150f;

    [Header("Экономика")]
    public float CurrentMoneyMultiplier { get; set; } = 1f;

    [Tooltip("Зачислять монеты за уровень на счёт и при смерти")]
    [SerializeField] private bool bankCoinsOnDeath = true;

    public float CurrentTime { get; private set; }
    public float WarningThreshold => timerConfig != null ? timerConfig.warningThreshold : 30f;
    public bool IsTimerPaused { get; set; } = false;
    public bool IsPaused { get; private set; } = false;
    public bool IsLastHopeActive { get; private set; } = false;
    
    public bool HasLevelKey { get; private set; } = false;
    public event Action OnKeyCollected;
    public event Action OnKeyConsumed;

    /// <summary>Золотые ключи хранятся в облачном сейве и не сгорают при смерти.</summary>
    public int GoldenKeys => YG2.saves != null ? YG2.saves.goldenKeys : 0;
    public event Action OnGoldenKeysChanged;

    // События для UI, фонарика, спавнера монстров и звуков
    public event Action<float, bool> OnTimerChanged; // (оставшееся время, режим тревоги)
    public event Action<float> OnTimeAdded;          // (сколько секунд добавлено бустером)
    public event Action OnTimeExpired;               // (вход в режим "Последней надежды")

    private bool isGameOver = false;
    private bool isLevelCompleted = false;
    private bool reviveUsed;
    public bool IsGameOver => isGameOver;
    public bool IsLevelCompleted => isLevelCompleted;
    public LevelRunStatistics RunStatistics { get; private set; } = new LevelRunStatistics();
    private bool runStarted;
    private bool CanAccumulateRunStatistics =>
        runStarted && !isGameOver && !isLevelCompleted && !isLeavingLevel &&
        !IsPaused && !IsTimerPaused && Time.timeScale > 0f &&
        !YG2.isPauseGame && !YG2.nowAdsShow && PauseGameYG.inst == null;
    public bool CanRevive => isGameOver && !isLevelCompleted && !isLeavingLevel && !reviveUsed;

    // Защита от двойного вызова кнопками (Inspector + код), иначе сцена грузится дважды.
    private bool isLeavingLevel;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (deathScreen != null) deathScreen.SetActive(false);
        if (victoryScreen != null) victoryScreen.SetActive(false);

        CurrentTime = GetInitialLevelTime();
        OnTimerChanged?.Invoke(CurrentTime, CurrentTime <= WarningThreshold);

        // Сессия начинается с нуля; множитель сбрасывается после прошлого уровня.
        Wallet.ResetSession();
        CurrentMoneyMultiplier = 1f;
        RunStatistics = new LevelRunStatistics();
        runStarted = true;

        StartCoroutine(AutoSaveRoutine());
    }

    void Update()
    {
        // Независимо от обратного отсчёта и временных бустеров. Последняя
        // надежда тоже активная игра; смерть/пауза/реклама не входят в результат.
        RunStatistics.Advance(Time.unscaledDeltaTime, CanAccumulateRunStatistics);
        if (isGameOver || isLevelCompleted || IsTimerPaused || IsLastHopeActive) return;

        if (CurrentTime > 0f)
        {
            CurrentTime -= Time.deltaTime;

            if (CurrentTime <= 0f)
            {
                CurrentTime = 0f;
                IsLastHopeActive = true;
                OnTimerChanged?.Invoke(0f, true);
                OnTimeExpired?.Invoke();
                Debug.Log("[GameManager] Время вышло — активирован режим 'Последней надежды'.");
                return;
            }

            OnTimerChanged?.Invoke(CurrentTime, CurrentTime <= WarningThreshold);
        }
    }

    /// <summary>
    /// Пауза по чтению записки: останавливает и таймер, и все скрипты на Time.deltaTime
    /// (батарея фонарика, спавн, враги и их таймеры).
    /// </summary>
    public void SetPaused(bool paused)
    {
        if (isGameOver || isLevelCompleted) return;

        IsPaused = paused;
        IsTimerPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    private float GetInitialLevelTime()
    {
        if (useCustomLevelTime)
            return customLevelTime;

        return timerConfig != null ? timerConfig.defaultLevelTime : 150f;
    }

    // Вызывается из TimeBooster (после 00:00 время уже не вернуть)
    public void AddLevelTime(float amount)
    {
        if (isGameOver || isLevelCompleted || IsLastHopeActive || amount <= 0f) return;

        CurrentTime += amount;
        OnTimeAdded?.Invoke(amount);
        OnTimerChanged?.Invoke(CurrentTime, CurrentTime <= WarningThreshold);
        Debug.Log($"[GameManager] Добавлено +{amount} сек. Осталось: {CurrentTime:F1} сек.");
    }

    // Централизованное начисление монет с учётом бустера дохода
    public void AddCoins(int baseAmount)
    {
        int finalAmount = Mathf.RoundToInt(baseAmount * CurrentMoneyMultiplier);
        Wallet.AddToSession(finalAmount);
        GameEvents.CoinsCollected(finalAmount);
        Debug.Log($"[GameManager] Получено монет: {finalAmount} (Множитель: x{CurrentMoneyMultiplier})");
    }
    
    public void CollectKey()
    {
        if (HasLevelKey) return;
        HasLevelKey = true;
        OnKeyCollected?.Invoke();
        Debug.Log("[GameManager] Игрок подобрал ключ от выхода!");
    }

    public void AddGoldenKeys(int amount)
    {
        if (amount <= 0 || YG2.saves == null) return;

        YG2.saves.goldenKeys += amount;
        YG2.SaveProgress();
        OnGoldenKeysChanged?.Invoke();
        Debug.Log($"[GameManager] Золотых ключей добавлено: {amount}. Всего: {GoldenKeys}");
    }

    public bool TrySpendGoldenKey()
    {
        if (GoldenKeys <= 0 || YG2.saves == null) return false;

        YG2.saves.goldenKeys--;
        YG2.SaveProgress();
        OnGoldenKeysChanged?.Invoke();
        Debug.Log($"[GameManager] Золотой ключ использован. Осталось: {GoldenKeys}");
        return true;
    }

    /// <summary>Ключ тратится при открытии двери выхода.</summary>
    public bool ConsumeLevelKey()
    {
        if (!HasLevelKey) return false;

        HasLevelKey = false;
        OnKeyConsumed?.Invoke();
        Debug.Log("[GameManager] Ключ использован и удалён из инвентаря.");
        return true;
    }

    public void CompleteLevel(int levelId = -1)
    {
        if (isGameOver || isLevelCompleted) return;
        isLevelCompleted = true;

        int completedId = levelId > 0 ? levelId : currentLevelId;
        GameEvents.LevelCompleted(completedId);
        BankRunCoins();
        YG2.SaveProgress();

        Time.timeScale = 0f;
        if (victoryScreen != null) victoryScreen.SetActive(true);
    }

    public void LoadNextLevel()
    {
        if (isLeavingLevel) return;
        isLeavingLevel = true;

        Time.timeScale = 1f;
        YG2.SaveProgress();
        if (YG2.isSDKEnabled) YG2.InterstitialAdvShow();

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextIndex < SceneManager.sceneCountInBuildSettings)
            SceneManager.LoadScene(nextIndex);
        else
            SceneManager.LoadScene("Menu");
    }

    public void GameOver()
    {
        if (isGameOver || isLevelCompleted) return;
        isGameOver = true;

        if (bankCoinsOnDeath) BankRunCoins();
        YG2.SaveProgress();
        // Закрываем возможный overlay записки, не снимая состояние смерти.
        if (NoteReader.Instance != null) NoteReader.Instance.Close();
        GameEvents.PlayerDied();
        Time.timeScale = 0f;

        if (deathScreen != null)
        {
            deathScreen.SetActive(true);
            deathScreen.GetComponent<DeathScreen>()?.BeginDeathSequence(this);
        }
    }

    /// <summary>Вызывается экраном смерти только после награды и закрытия рекламы.</summary>
    public bool TryRevive()
    {
        if (!CanRevive || YG2.isPauseGame || YG2.nowAdsShow || PauseGameYG.inst != null)
            return false;
        PlayerHealth health = PlayerHealth.Instance;
        if (health == null || !health.ReviveFull()) return false;

        reviveUsed = true;
        isGameOver = false;
        IsPaused = false;
        IsTimerPaused = false;
        // Время, заряд/Последняя надежда, ключ, враги и лут остаются как были.
        // Ни BankSession, ни ResetSession, ни события наград здесь не вызываются.
        if (deathScreen != null) deathScreen.SetActive(false);
        GameEvents.PlayerRevived();
        Time.timeScale = 1f;
        return true;
    }

    public void RestartLevel()
    {
        LeaveLevel(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
    }

    public void BackToMenu()
    {
        LeaveLevel(() => SceneManager.LoadScene("Menu"));
    }

    private void LeaveLevel(Action loadScene)
    {
        if (isLeavingLevel) return;
        isLeavingLevel = true;
        float previousTimeScale = Time.timeScale;
        bool previousAudioPause = AudioListener.pause;
        try
        {
            Time.timeScale = 1f;
            YG2.SaveProgress();
            if (YG2.isSDKEnabled) YG2.InterstitialAdvShow();
            loadScene();
        }
        catch
        {
            isLeavingLevel = false;
            PauseGameYG.SetState(previousTimeScale, previousAudioPause,
                Cursor.visible, Cursor.lockState);
            throw;
        }
    }

    private IEnumerator AutoSaveRoutine()
    {
        var waitForSeconds = new WaitForSeconds(60f);
        while (true)
        {
            yield return waitForSeconds;
            if (Time.timeScale > 0f) YG2.SaveProgress();
        }
    }

    private void OnEnable() => GameEvents.OnEnemyOvercome += RecordEnemyAction;
    private void OnDisable() => GameEvents.OnEnemyOvercome -= RecordEnemyAction;

    private void RecordEnemyAction()
    {
        if (CanAccumulateRunStatistics) RunStatistics.RecordEnemyAction();
    }

    private void BankRunCoins()
    {
        bool hasSave = YG2.saves != null;
        int amount = Wallet.BankSession();
        // В том числе учитываем уже зачисленное при смерти до возрождения.
        // Никаких новых начислений и изменений формата сохранения.
        if (hasSave) RunStatistics.RecordBankedCoins(amount);
    }
}
