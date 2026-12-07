using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [Header("Sound UI")]
    public UnityEngine.UI.Image bgmButtonImage; // Nút Nhạc
    public UnityEngine.UI.Image sfxButtonImage; // Nút Âm thanh

    [Header("Bonus Words System")]
    public TextAsset dictionaryFile;
    public int bonusCoinReward = 5;

    private HashSet<string> validDictionary = new HashSet<string>();
    private HashSet<string> foundBonusWords = new HashSet<string>();

    [Header("References")]
    public BoardController boardController;
    public InputController inputController;

    [Header("Level Data")]
    public TextAsset levelDatabaseFile;

    [Header("World Settings")]
    public UnityEngine.UI.Image gameplayBackground;
    public Sprite[] worldBackgrounds;

    [Header("Economy")]
    public TextMeshProUGUI coinText;
    private int currentCoins = 0;

    [Header("Pause Menu")]
    public GameObject pausePanel;

    [Header("Effects")]
    public ParticleSystem winConfetti;

    [Header("UI - Thắng Level")]
    public GameObject winPanel;
    public TextMeshProUGUI winText;
    public Button nextLevelButton;

    [Header("Tutorial & Level Info")]
    public TextMeshProUGUI levelInfoText;
    public GameObject hintTutorialObj;

    private List<LevelData> allLevels;
    private int currentLevelIndex = 0;
    private int totalWords = 0;
    private int foundWords = 0;
    private int displayedCoins = 0;
    private int currentCombo = 0;
    private int maxCombo = 0;
    private int comboBonusCoins = 0;
    private int goldenTilesBonusCoins = 0;
    private string lastSolvedWord;
    private int hintsUsedThisLevel = 0;
    private int lastClearReward = 0;
    private bool hasDoubledWinReward = false;
    private const float BlitzWindow = 12f;
    private float blitzTimer = 0f;
    private int blitzStreak = 0;
    private int lastTimerTickSec = -1;
    private bool isPaused;
    private bool isBonusPopupOpen;
    private bool levelFinished;
    private bool isTimeUp;
    private bool isDailyChallengeRun;
    private string dailyRunDate;
    private float remainingTime;
    private float totalTimeLimit;
    private float lastProgressTime;
    private bool hintNudgeShown;
    private int endlessStreak = 0;
    private readonly List<int> recentEndlessIndices = new List<int>();
    private List<string> foundMainWordList = new List<string>();
    private TextMeshProUGUI toastText;
    private CanvasGroup toastGroup;
    private Coroutine toastRoutine;
    private Coroutine coinAnimRoutine;
    private GameplayUIPolish uiPolish;

    public bool CanInteract => !isPaused && !isBonusPopupOpen && !levelFinished && !isTimeUp;
    public IReadOnlyCollection<string> FoundBonusWords => foundBonusWords;
    public int CurrentCoins => currentCoins;
    public int CurrentLevelIndex => currentLevelIndex;
    public int LastEarnedStars { get; private set; }
    public bool IsTimedMode { get; private set; }
    public bool IsBlitzMode { get; private set; }
    public bool IsEndlessMode { get; private set; }
    public int CurrentEndlessStreak => endlessStreak;
    public float RemainingTime => remainingTime;
    public float TotalTimeLimit => totalTimeLimit;
    public LevelData ActiveLevelData => (allLevels != null && currentLevelIndex >= 0 && currentLevelIndex < allLevels.Count) ? allLevels[currentLevelIndex] : null;

    void Start()
    {
#if ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
        Input.multiTouchEnabled = false;
#endif
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;

        if (dictionaryFile != null)
        {
            string[] words = dictionaryFile.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string w in words)
            {
                validDictionary.Add(w.Trim().ToUpper());
            }
            Debug.Log($"📚 Đã nạp {validDictionary.Count} từ vựng vào bộ nhớ.");
        }

        if (levelDatabaseFile != null)
        {
            LevelCollection collection = JsonUtility.FromJson<LevelCollection>(levelDatabaseFile.text);
            if (collection != null)
            {
                allLevels = collection.levels;
            }
            else
            {
                allLevels = new List<LevelData>();
            }
        }
        else
        {
            Debug.LogError("⚠ CẢNH BÁO: Bạn chưa kéo file JSON vào ô Level Database File trong GameManager!");
            allLevels = new List<LevelData>();
        }

        if (winPanel != null) winPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(LoadNextLevel);

        IsEndlessMode = PlayerPrefs.GetInt(PlayerProfile.KeyIsEndlessRun, 0) == 1;
        endlessStreak = 0;
        recentEndlessIndices.Clear();
        isDailyChallengeRun = !IsEndlessMode && PlayerPrefs.GetInt(PlayerProfile.KeyIsDailyRun, 0) == 1;
        if (isDailyChallengeRun)
        {
            dailyRunDate = PlayerProfile.TodayString();
            currentLevelIndex = PlayerProfile.GetDailyChallengeLevelIndex(allLevels.Count);
        }
        else if (IsEndlessMode)
        {
            currentLevelIndex = PickNextEndlessLevelIndex();
        }
        else
        {
            int unlockedLevel = PlayerPrefs.GetInt(PlayerProfile.KeyMaxUnlocked, 0);
            currentLevelIndex = Mathf.Clamp(PlayerPrefs.GetInt(PlayerProfile.KeyCurrentLevel, 0), 0,
                Mathf.Clamp(unlockedLevel, 0, allLevels.Count - 1));
        }
        currentCoins = PlayerPrefs.GetInt("Coins", 100);
        displayedCoins = currentCoins;
        UpdateCoinUI(animate: false);

        uiPolish = gameObject.GetComponent<GameplayUIPolish>();
        if (uiPolish == null) uiPolish = gameObject.AddComponent<GameplayUIPolish>();
        uiPolish.Initialize(this);
        WordPronouncer.WarmUp();
        UpdateAudioUI();

        LoadLevel(currentLevelIndex);
    }

    int PickNextEndlessLevelIndex()
    {
        if (allLevels == null || allLevels.Count == 0) return 0;
        int minIdx = endlessStreak < 2 ? 3 : (endlessStreak < 5 ? 15 : 25);
        int maxExclusive = endlessStreak < 2
            ? Mathf.Min(25, allLevels.Count)
            : (endlessStreak < 5 ? Mathf.Min(56, allLevels.Count) : allLevels.Count);
        if (minIdx >= maxExclusive) minIdx = 0;

        int chosen = minIdx;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            int cand = Random.Range(minIdx, maxExclusive);
            if (!recentEndlessIndices.Contains(cand))
            {
                chosen = cand;
                break;
            }
        }
        recentEndlessIndices.Add(chosen);
        if (recentEndlessIndices.Count > 12) recentEndlessIndices.RemoveAt(0);
        return chosen;
    }

    void LoadLevel(int index)
    {
        if (allLevels == null || allLevels.Count == 0)
        {
            Debug.LogError("Không có dữ liệu màn chơi hợp lệ.");
            ShowToast("Không thể tải dữ liệu màn chơi", new Color(1f, 0.4f, 0.35f));
            return;
        }

        if (index < 0 || index >= allLevels.Count)
        {
            PlayerPrefs.SetInt("SelectedLevel", Mathf.Clamp(index, 0, allLevels.Count - 1));
            PlayerPrefs.Save();
            UnityEngine.SceneManagement.SceneManager.LoadScene("LevelSelection");
            return;
        }

        WordPronouncer.Stop();

        // Đồng bộ nền màn chơi 100% theo 8 chương bản đồ
        int worldIndex = Mathf.Clamp(index / 10, 0, 7);
        if (gameplayBackground != null)
        {
            string[] proWorldNames = { "bg_world_1_snow", "bg_world_2_desert", "bg_world_3_forest", "bg_world_4_volcano", "bg_world_5_ocean", "bg_world_6_cosmos", "bg_world_7_sakura", "bg_world_8_sky" };
            Sprite proBg = UITheme.LoadProSprite(proWorldNames[worldIndex]);
            if (proBg != null)
            {
                gameplayBackground.sprite = proBg;
                gameplayBackground.color = Color.white;
            }
            else if (worldBackgrounds != null && worldBackgrounds.Length > 0)
            {
                int fallbackIdx = Mathf.Clamp(worldIndex, 0, worldBackgrounds.Length - 1);
                gameplayBackground.sprite = worldBackgrounds[fallbackIdx];
            }
        }

        if (winPanel != null) winPanel.SetActive(false);
        if (winConfetti != null) winConfetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        levelFinished = false;
        isPaused = false;
        isBonusPopupOpen = false;
        isTimeUp = false;
        currentCombo = 0;
        maxCombo = 0;
        comboBonusCoins = 0;
        goldenTilesBonusCoins = 0;
        hintsUsedThisLevel = 0;
        lastSolvedWord = null;
        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
            toastRoutine = null;
        }
        if (uiPolish != null) uiPolish.ResetWordFeedback();
        lastClearReward = 0;
        hasDoubledWinReward = false;
        Time.timeScale = 1f;
        if (inputController != null)
        {
            inputController.SetInteractionEnabled(true);
            inputController.SetFeverMode(false);
        }
        lastProgressTime = Time.unscaledTime;
        hintNudgeShown = false;

        LevelData level = allLevels[index];
        foundWords = 0;
        totalWords = level.words.Count;

        IsTimedMode = (level.mode == "timed" && level.timeLimit > 0);
        IsBlitzMode = (level.mode == "blitz");
        totalTimeLimit = IsTimedMode ? level.timeLimit : 0f;
        remainingTime = totalTimeLimit;
        lastTimerTickSec = -1;
        blitzTimer = 0f;
        blitzStreak = 0;

        if (SoundManager.instance != null)
        {
            bool intense = (level.mode == "timed" || level.mode == "blitz" || level.mode == "boss");
            SoundManager.instance.PlayBgmTrack(intense ? SoundManager.BgmTrack.Tension : SoundManager.BgmTrack.Relax);
        }

        foundMainWordList.Clear();
        foundBonusWords.Clear();

        if (boardController != null) boardController.BuildBoard(level);
        if (inputController != null) inputController.SetupLetters(level.levelLetters);

        // Khôi phục tiến độ đang chơi dở nếu có (bỏ qua nếu đang chơi Vô Tận)
        if (!IsEndlessMode)
            RestoreSavedLevelProgress(index);

        // ---- CODE HIỂN THỊ THÔNG TIN & HƯỚNG DẪN TÂN THỦ ----
        UpdateLevelInfoUI();
        if (uiPolish != null)
        {
            uiPolish.SetAmbientTheme(worldIndex);
            uiPolish.ApplyEquippedBoardTheme();
            uiPolish.ConfigureModeHeader(level, IsTimedMode, isDailyChallengeRun);
            uiPolish.UpdateTimerUI(remainingTime, totalTimeLimit);
            uiPolish.UpdateBlitzBar(0f, 0, IsBlitzMode);
            uiPolish.UpdateProgress(foundWords, totalWords, animate: false);
            uiPolish.UpdateBonusJar(foundBonusWords.Count, pulse: false);
            uiPolish.UpdateFeverState(0);
            uiPolish.SetHintNudgeActive(false);
            uiPolish.UpdateMeaningClueBadge(boardController != null && boardController.HasFreeMeaningClue);
            uiPolish.HideTimeUpPopup();
        }

        bool showGuidedSwipe = !IsEndlessMode && !isDailyChallengeRun && index == 0 && foundWords == 0 && !PlayerProfile.IsSwipeTutorialCompleted();
        if (hintTutorialObj != null)
            hintTutorialObj.SetActive(false);

        if (showGuidedSwipe && inputController != null && level.words != null && level.words.Count > 0)
        {
            inputController.StartSwipeTutorial(level.words[0].word);
            ShowToast("Vuốt nối các chữ cái theo bàn tay hướng dẫn!", UITheme.GoldSoft);
        }
        // -----------------------------------------------------

        Debug.Log($"▶ Bắt đầu màn {index + 1} — cần tìm {totalWords} từ (đã khôi phục {foundWords})");
    }

    string ProgressKey(string section, int levelIndex)
    {
        return isDailyChallengeRun ? $"DailyLevelProg_{section}" : $"LevelProg_{section}_{levelIndex}";
    }

    void RestoreSavedLevelProgress(int levelIndex)
    {
        if (isDailyChallengeRun && PlayerPrefs.GetString(PlayerProfile.KeyDailyProgressDate, "") != dailyRunDate)
            return;

        string mainRaw = PlayerPrefs.GetString(ProgressKey("Main", levelIndex), "");
        if (!string.IsNullOrEmpty(mainRaw) && boardController != null)
        {
            string[] savedMain = mainRaw.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (savedMain.Length < totalWords)
            {
                int restored = boardController.RestoreFoundWords(savedMain);
                foundWords = restored;
                foreach (string w in savedMain)
                {
                    string key = w.Trim().ToUpper();
                    if (!string.IsNullOrEmpty(key) && !foundMainWordList.Contains(key))
                        foundMainWordList.Add(key);
                }
            }
            else
            {
                ClearSavedLevelProgress(levelIndex);
            }
        }

        hintsUsedThisLevel = Mathf.Max(0, PlayerPrefs.GetInt(ProgressKey("HintCount", levelIndex), 0));
        if (boardController != null)
            boardController.RestoreHintCells(PlayerPrefs.GetString(ProgressKey("HintCells", levelIndex), ""));

        string bonusRaw = PlayerPrefs.GetString(ProgressKey("Bonus", levelIndex), "");
        if (!string.IsNullOrEmpty(bonusRaw))
        {
            string[] savedBonus = bonusRaw.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string w in savedBonus)
            {
                string key = w.Trim().ToUpper();
                if (!string.IsNullOrEmpty(key)) foundBonusWords.Add(key);
            }
        }
    }

    void SaveLevelProgress()
    {
        if (IsEndlessMode) return;
        if (isDailyChallengeRun)
            PlayerPrefs.SetString(PlayerProfile.KeyDailyProgressDate, dailyRunDate);
        PlayerPrefs.SetInt(ProgressKey("HintCount", currentLevelIndex), hintsUsedThisLevel);
        if (boardController != null)
            PlayerPrefs.SetString(ProgressKey("HintCells", currentLevelIndex), boardController.SerializeHintCells());
        PlayerPrefs.SetString(ProgressKey("Main", currentLevelIndex), string.Join(",", foundMainWordList));
        PlayerPrefs.SetString(ProgressKey("Bonus", currentLevelIndex), string.Join(",", foundBonusWords));
        PlayerPrefs.Save();
    }

    void ClearSavedLevelProgress(int levelIndex)
    {
        if (IsEndlessMode) return;
        if (isDailyChallengeRun)
            PlayerPrefs.DeleteKey(PlayerProfile.KeyDailyProgressDate);
        PlayerPrefs.DeleteKey(ProgressKey("HintCount", levelIndex));
        PlayerPrefs.DeleteKey(ProgressKey("HintCells", levelIndex));
        PlayerPrefs.DeleteKey(ProgressKey("Main", levelIndex));
        PlayerPrefs.DeleteKey(ProgressKey("Bonus", levelIndex));
        PlayerPrefs.Save();
    }

    void UpdateLevelInfoUI()
    {
        if (levelInfoText == null || allLevels == null || currentLevelIndex < 0 || currentLevelIndex >= allLevels.Count)
            return;

        LevelData level = allLevels[currentLevelIndex];
        string topicName = string.IsNullOrEmpty(level.topic) ? "Từ vựng" : level.topic;
        levelInfoText.text = IsEndlessMode
            ? $"Vô Tận  •  Màn #{endlessStreak + 1} - {topicName}\nĐã tìm: {foundWords}/{totalWords} từ"
            : $"Màn {currentLevelIndex + 1} - {topicName}\nĐã tìm: {foundWords}/{totalWords} từ";
    }

    // Hàm này chạy liên tục để kiểm tra thao tác chạm ngoài màn hình
    void Update()
    {
        if (hintTutorialObj != null && hintTutorialObj.activeSelf)
        {
            if (GameInput.IsPrimaryPointerDownThisFrame())
            {
                HideHintTutorial();
            }
        }

        if (CanInteract && IsTimedMode && totalTimeLimit > 0f)
        {
            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                if (uiPolish != null) uiPolish.UpdateTimerUI(0f, totalTimeLimit);
                TriggerTimeUp();
            }
            else if (uiPolish != null)
            {
                uiPolish.UpdateTimerUI(remainingTime, totalTimeLimit);
                int secLeft = Mathf.CeilToInt(remainingTime);
                if (secLeft <= 10 && secLeft > 0 && secLeft != lastTimerTickSec)
                {
                    lastTimerTickSec = secLeft;
                    if (SoundManager.instance != null) SoundManager.instance.PlayTimerTick();
                }
            }
        }

        if (CanInteract && IsBlitzMode && blitzTimer > 0f)
        {
            blitzTimer = Mathf.Max(0f, blitzTimer - Time.deltaTime);
            if (blitzTimer <= 0f) blitzStreak = 0;
            if (uiPolish != null) uiPolish.UpdateBlitzBar(blitzTimer / BlitzWindow, blitzStreak, true);
        }

        if (CanInteract && !hintNudgeShown && (Time.unscaledTime - lastProgressTime) >= 18f)
        {
            hintNudgeShown = true;
            if (uiPolish != null) uiPolish.SetHintNudgeActive(true);
        }

        if (GameInput.IsBackPressedThisFrame())
        {
            HandleAndroidBack();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && CanInteract)
            PauseGame();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && CanInteract)
            PauseGame();
    }

    void HandleAndroidBack()
    {
        if (boardController != null && boardController.IsTargetingHint)
        {
            boardController.CancelTargetHintMode();
            ShowToast("Đã hủy chọn ô gợi ý", UITheme.GoldSoft);
            return;
        }
        if (uiPolish != null && uiPolish.CloseTopOpenPopup())
            return;
        if (isPaused)
        {
            ResumeGame();
            return;
        }
        if (!levelFinished && !isTimeUp)
            PauseGame();
    }

    void ResetIdleProgressTimer()
    {
        lastProgressTime = Time.unscaledTime;
        if (hintNudgeShown)
        {
            hintNudgeShown = false;
            if (uiPolish != null) uiPolish.SetHintNudgeActive(false);
        }
    }

    public RectTransform GetBonusJarRect() => uiPolish != null ? uiPolish.GetBonusJarRect() : null;

    public void OnWrongAttempt()
    {
        currentCombo = 0;
        if (inputController != null) inputController.SetFeverMode(false);
        if (uiPolish != null) uiPolish.UpdateFeverState(0);
        ShowToast("Chưa đúng. Thử nối từ khác!", new Color(1f, 0.78f, 0.68f));
    }

    public void OnHintUsed()
    {
        hintsUsedThisLevel++;
        ResetIdleProgressTimer();
    }

    public void SaveHintProgress()
    {
        if (!levelFinished && !IsEndlessMode)
            SaveLevelProgress();
        else
            PlayerPrefs.Save();
    }

    public void OnMeaningClueUsed()
    {
        ResetIdleProgressTimer();
        if (uiPolish != null && boardController != null)
            uiPolish.UpdateMeaningClueBadge(boardController.HasFreeMeaningClue);
    }

    public void OnGoldenTilesCollected(int bonus)
    {
        if (bonus <= 0) return;
        goldenTilesBonusCoins += bonus;
        AddCoins(bonus);
        ShowToast($"Ô Vàng Vận May! +{bonus} vàng", UITheme.GoldSoft);
        RectTransform target = coinText != null ? coinText.rectTransform : null;
        GameVFX.SpawnCoinBurst(this, boardController != null ? boardController.transform.position : Vector3.zero, target, 6);
    }

    public void OnFrostTilesShattered(int bonus)
    {
        if (bonus <= 0) return;
        goldenTilesBonusCoins += bonus;
        AddCoins(bonus);
        ShowToast($"Phá Băng! +{bonus} vàng", new Color(0.56f, 0.90f, 1f));
        RectTransform target = coinText != null ? coinText.rectTransform : null;
        GameVFX.SpawnCoinBurst(this, boardController != null ? boardController.transform.position : Vector3.zero, target, 6);
    }

    void TriggerTimeUp()
    {
        if (isTimeUp || levelFinished) return;
        isTimeUp = true;
        if (boardController != null) boardController.CancelTargetHintMode();
        if (inputController != null) inputController.SetInteractionEnabled(false);
        if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
        if (uiPolish != null) uiPolish.ShowTimeUpPopup();
    }

    public void ExtendTimedModeCoins()
    {
        if (!isTimeUp || levelFinished) return;
        if (!SpendCoins(30))
        {
            ShowToast("Không đủ 30 vàng!", new Color(1f, 0.45f, 0.35f));
            return;
        }
        remainingTime += 30f;
        totalTimeLimit = Mathf.Max(totalTimeLimit, remainingTime);
        isTimeUp = false;
        if (inputController != null)
        {
            inputController.SetInteractionEnabled(true);
            inputController.SetFeverMode(false);
        }
        lastProgressTime = Time.unscaledTime;
        hintNudgeShown = false;
        if (uiPolish != null)
        {
            uiPolish.HideTimeUpPopup();
            uiPolish.UpdateTimerUI(remainingTime, totalTimeLimit);
        }
        ShowToast("+30 giây! Tiếp tục nào!", UITheme.Emerald);
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void ExtendTimedModeFreeAd()
    {
        if (!isTimeUp || levelFinished) return;
        if (!AdRewardService.CanWatchRewardedAd())
        {
            ShowToast("Đã hết lượt xem quảng cáo hôm nay!", new Color(1f, 0.45f, 0.35f));
            return;
        }
        AdRewardService.ShowRewardedAd(this, "time_extend", () =>
        {
            if (this == null || !isTimeUp || levelFinished) return;
            remainingTime += 30f;
            totalTimeLimit = Mathf.Max(totalTimeLimit, remainingTime);
            isTimeUp = false;
            if (inputController != null)
        {
            inputController.SetInteractionEnabled(true);
            inputController.SetFeverMode(false);
        }
        lastProgressTime = Time.unscaledTime;
        hintNudgeShown = false;
            if (uiPolish != null)
            {
                uiPolish.HideTimeUpPopup();
                uiPolish.UpdateTimerUI(remainingTime, totalTimeLimit);
            }
            ShowToast("+30 giây miễn phí! Tiếp tục nào!", UITheme.Emerald);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
        });
    }

    public void ShowWordMeaningCard(List<WordData> words)
    {
        if (uiPolish == null || words == null || words.Count == 0) return;
        uiPolish.ShowWordMeaningPopup(words);
    }

    public void PromptCoinRefill(int neededCoins)
    {
        if (uiPolish != null)
            uiPolish.ShowCoinShopPopup(neededCoins);
    }

    public void WatchAdForCoins()
    {
        if (!AdRewardService.CanWatchRewardedAd())
        {
            ShowToast("Hôm nay bạn đã nhận đủ 8 lần quảng cáo!", new Color(1f, 0.55f, 0.35f));
            return;
        }
        AdRewardService.ShowRewardedAd(this, "gameplay_refill", () =>
        {
            AddCoins(50);
            if (SoundManager.instance != null) SoundManager.instance.PlayCoin();
            ShowToast("+50 vàng thưởng!", UITheme.GoldSoft);
            if (uiPolish != null) uiPolish.HideCoinShopPopup();
        });
    }

    public void ClaimDoubleWinReward()
    {
        if (hasDoubledWinReward || lastClearReward <= 0) return;
        if (!AdRewardService.CanWatchRewardedAd())
        {
            ShowToast("Đã hết lượt nhận x2 hôm nay!", new Color(1f, 0.55f, 0.35f));
            return;
        }
        AdRewardService.ShowRewardedAd(this, "win_double", () =>
        {
            hasDoubledWinReward = true;
            int bonus = lastClearReward;
            AddCoins(bonus);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
            if (uiPolish != null) uiPolish.MarkDoubleRewardClaimed(bonus);
            ShowToast($"Nhân đôi phần thưởng! +{bonus} vàng", UITheme.GoldSoft);
        });
    }

    public void ReplayCurrentLevel()
    {
        if (!levelFinished && !isTimeUp) return;
        ClearSavedLevelProgress(currentLevelIndex);
        LoadLevel(currentLevelIndex);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void AdminQuickWinLevel()
    {
        if (levelFinished) return;
        if (isPaused) ResumeGame();
        foundWords = totalWords;
        ShowWinPanel();
    }

#endif

    public void OnWordFound(string word, string meaning = "")
    {
        if (levelFinished || foundMainWordList.Contains(word)) return;
        ResetIdleProgressTimer();
        foundWords++;
        foundMainWordList.Add(word);
        lastSolvedWord = word;

        currentCombo++;
        if (currentCombo > maxCombo) maxCombo = currentCombo;
        PlayerProfile.RecordComboStreak(currentCombo);
        PlayerProfile.RecordDailyCombo(currentCombo);

        int comboReward = currentCombo == 2 ? 2 : (currentCombo == 3 ? 3 : (currentCombo >= 4 ? 5 : 0));
        if (comboReward > 0)
        {
            comboBonusCoins += comboReward;
            AddCoins(comboReward);
        }

        int blitzBonus = 0;
        if (IsBlitzMode)
        {
            if (blitzTimer > 0f)
            {
                blitzStreak++;
                blitzBonus = Mathf.Min(8, 2 + blitzStreak * 2);
                comboBonusCoins += blitzBonus;
                AddCoins(blitzBonus);
            }
            blitzTimer = BlitzWindow;
            if (uiPolish != null) uiPolish.UpdateBlitzBar(1f, blitzStreak, true);
        }

        if (inputController != null)
            inputController.SetFeverMode(currentCombo >= 3);

        UpdateLevelInfoUI();
        if (uiPolish != null)
        {
            uiPolish.UpdateProgress(foundWords, totalWords, animate: true);
            uiPolish.UpdateFeverState(currentCombo);
        }

        if (comboReward > 0 || blitzBonus > 0)
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayCombo(currentCombo);
            RectTransform target = coinText != null ? coinText.rectTransform : null;
            GameVFX.SpawnCoinBurst(this, boardController != null ? boardController.transform.position : Vector3.zero, target, 4);
        }

        // Hiện nghĩa tiếng Việt song ngữ + thông báo chuỗi Combo / Tốc Độ nếu có
        int totalToastBonus = comboReward + blitzBonus;
        if (!string.IsNullOrEmpty(meaning))
        {
            string comboTag = totalToastBonus > 0 ? $"  •  Combo x{currentCombo} (+{totalToastBonus} vàng)" : "";
            ShowToast($"{word}: {meaning}{comboTag}", totalToastBonus > 0 ? UITheme.GoldSoft : new Color(0.75f, 1f, 0.82f), word);
        }
        else if (totalToastBonus > 0)
        {
            ShowToast($"Combo x{currentCombo}! +{totalToastBonus} vàng", UITheme.GoldSoft);
        }

        WordPronouncer.Speak(word, forceEvenIfAutoOff: false);
        Debug.Log($"✅ Tìm được: {word} ({foundWords}/{totalWords}) | Combo x{currentCombo}");

        if (!IsEndlessMode && !isDailyChallengeRun && currentLevelIndex == 0 && !PlayerProfile.IsSwipeTutorialCompleted())
        {
            PlayerProfile.MarkSwipeTutorialCompleted();
            if (inputController != null) inputController.StopSwipeTutorial();
        }

        if (foundWords >= totalWords)
        {
            ShowWinPanel();
        }
        else if (!IsEndlessMode)
        {
            SaveLevelProgress();
        }
    }

    int GetLevelClearReward(int levelIndex)
    {
        if (levelIndex < 10) return 10;
        if (levelIndex < 20) return 15;
        if (levelIndex < 30) return 20;
        if (levelIndex < 40) return 25;
        if (levelIndex < 50) return 30;
        if (levelIndex < 60) return 35;
        if (levelIndex < 70) return 40;
        return 45;
    }

    void ShowWinPanel()
    {
        if (levelFinished) return;
        levelFinished = true;
        if (boardController != null) boardController.CancelTargetHintMode();
        if (inputController != null) inputController.SetInteractionEnabled(false);

        if (winPanel != null)
        {
            winPanel.transform.SetAsLastSibling();
            winPanel.SetActive(true);
            if (uiPolish != null)
            {
                uiPolish.AnimatePopupOpen(winPanel);
                uiPolish.PlayWinConfetti();
            }
            if (winConfetti != null) winConfetti.Play();

            LevelData lv = ActiveLevelData;
            int starByHints = hintsUsedThisLevel == 0 ? 3 : (hintsUsedThisLevel == 1 ? 2 : 1);
            int starByTime = 3;
            if (IsTimedMode && totalTimeLimit > 0f)
            {
                float ratio = remainingTime / totalTimeLimit;
                starByTime = ratio >= 0.35f ? 3 : (ratio >= 0.12f ? 2 : 1);
            }
            LastEarnedStars = Mathf.Min(starByHints, starByTime);
            if (!IsEndlessMode && !isDailyChallengeRun)
                PlayerProfile.SetLevelStars(currentLevelIndex, LastEarnedStars);
            if (lv != null) PlayerProfile.RecordVocabWords(lv.words);

            int clearReward;
            bool completedDailyNow = false;
            int dailyBonus = 0;
            bool isEndlessMilestone = false;

            if (IsEndlessMode)
            {
                endlessStreak++;
                PlayerProfile.RecordEndlessStreak(endlessStreak);
                clearReward = 12 + Mathf.Min(18, endlessStreak * 2);
                if (endlessStreak % 3 == 0)
                {
                    dailyBonus = 25;
                    isEndlessMilestone = true;
                }
            }
            else
            {
                clearReward = GetLevelClearReward(currentLevelIndex);
                if (lv != null && lv.mode == "boss") clearReward += 15;
                if (IsTimedMode) clearReward *= 2;

                if (isDailyChallengeRun)
                {
                    if (dailyRunDate == PlayerProfile.TodayString() && !PlayerProfile.IsDailyChallengeCompletedToday())
                    {
                        dailyBonus = 35;
                        PlayerProfile.MarkDailyChallengeCompleted();
                        completedDailyNow = true;
                    }
                    PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
                }
            }

            int unlockedLevel = PlayerPrefs.GetInt(PlayerProfile.KeyMaxUnlocked, 0);
            bool newlyUnlocked = !IsEndlessMode && !isDailyChallengeRun && currentLevelIndex == unlockedLevel;
            if (newlyUnlocked)
                PlayerPrefs.SetInt(PlayerProfile.KeyMaxUnlocked, currentLevelIndex + 1);
            lastClearReward = clearReward + dailyBonus;
            AddCoins(lastClearReward);
            PlayerProfile.RecordDailyLevelCleared();
            if (!IsEndlessMode)
                ClearSavedLevelProgress(currentLevelIndex);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();

            bool isLastLevel = !IsEndlessMode && !isDailyChallengeRun && currentLevelIndex >= allLevels.Count - 1;
            int totalExtraCoins = comboBonusCoins + goldenTilesBonusCoins + dailyBonus;

            if (uiPolish != null)
            {
                uiPolish.UpdateWinPanelDetails(
                    LastEarnedStars,
                    lastClearReward,
                    foundBonusWords.Count,
                    totalExtraCoins,
                    lv != null ? lv.words : null,
                    completedDailyNow || isEndlessMilestone,
                    lastSolvedWord
                );
            }

            if (winText != null)
            {
                string prefix;
                if (IsEndlessMode)
                    prefix = isEndlessMilestone
                        ? $"VÔ TẬN • MỐC #{endlessStreak} (+25 MỐC)!\n"
                        : $"VÔ TẬN • VƯỢT MÀN #{endlessStreak}!\n";
                else
                    prefix = isDailyChallengeRun ? "HOÀN THÀNH THỬ THÁCH NGÀY!\n" : (isLastLevel ? "CHINH PHỤC TOÀN BỘ 80 MÀN!\n" : $"Màn {currentLevelIndex + 1} hoàn thành!\n");
                string unlockedMessage = newlyUnlocked && !isLastLevel
                    ? $"\nĐã mở khóa Màn {currentLevelIndex + 2}" : "";
                winText.text = $"{prefix}<color=#C67C00>+{lastClearReward} vàng</color>{unlockedMessage}";
            }

            if (nextLevelButton != null)
            {
                TextMeshProUGUI buttonText = nextLevelButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (buttonText != null)
                    buttonText.text = IsEndlessMode ? "MÀN VÔ TẬN TIẾP"
                        : isDailyChallengeRun ? "VỀ MENU" : isLastLevel ? "VỀ BẢN ĐỒ" : "MÀN TIẾP THEO";
            }

        }
    }

    public void UpdateCoinUI(bool animate = true)
    {
        if (coinText == null) return;
        if (!animate || !gameObject.activeInHierarchy)
        {
            displayedCoins = currentCoins;
            coinText.text = displayedCoins.ToString();
            return;
        }

        if (coinAnimRoutine != null) StopCoroutine(coinAnimRoutine);
        coinAnimRoutine = StartCoroutine(AnimateCoinRoutine(displayedCoins, currentCoins));
    }

    IEnumerator AnimateCoinRoutine(int from, int to)
    {
        float duration = 0.32f;
        float elapsed = 0f;
        Transform t = coinText.transform;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            displayedCoins = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, p)));
            coinText.text = displayedCoins.ToString();
            float punch = 1f + 0.14f * Mathf.Sin(p * Mathf.PI);
            t.localScale = Vector3.one * punch;
            yield return null;
        }
        displayedCoins = to;
        coinText.text = displayedCoins.ToString();
        t.localScale = Vector3.one;
        coinAnimRoutine = null;
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        PlayerPrefs.SetInt("Coins", currentCoins);
        PlayerPrefs.Save();
        UpdateCoinUI();
    }

    public bool SpendCoins(int amount, bool deferSave = false)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            PlayerPrefs.SetInt("Coins", currentCoins);
            if (!deferSave) PlayerPrefs.Save();
            UpdateCoinUI();
            return true;
        }
        return false;
    }

    void LoadNextLevel()
    {
        if (!levelFinished) return;
        if (isDailyChallengeRun)
        {
            GoHome();
            return;
        }

        if (IsEndlessMode)
        {
            currentLevelIndex = PickNextEndlessLevelIndex();
            LoadLevel(currentLevelIndex);
            return;
        }

        if (allLevels == null || currentLevelIndex >= allLevels.Count - 1)
        {
            PlayerPrefs.SetInt("SelectedLevel", Mathf.Max(0, allLevels == null ? 0 : allLevels.Count - 1));
            PlayerPrefs.Save();
            UnityEngine.SceneManagement.SceneManager.LoadScene("LevelSelection");
            return;
        }

        currentLevelIndex++;
        PlayerPrefs.SetInt("SelectedLevel", currentLevelIndex);
        PlayerPrefs.Save();
        LoadLevel(currentLevelIndex);
    }

    public void PauseGame()
    {
        if (levelFinished) return;
        isPaused = true;
        if (inputController != null) inputController.SetInteractionEnabled(false);
        if (pausePanel != null)
        {
            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
            if (uiPolish != null) uiPolish.AnimatePopupOpen(pausePanel);
        }
        Time.timeScale = 0f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (inputController != null) inputController.SetInteractionEnabled(CanInteract);
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void GoHome()
    {
        WordPronouncer.Stop();
        Time.timeScale = 1f;
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.Save();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    public void GoToLevelSelection()
    {
        WordPronouncer.Stop();
        Time.timeScale = 1f;
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.Save();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        UnityEngine.SceneManagement.SceneManager.LoadScene("LevelSelection");
    }

    public void SetBonusPopupOpen(bool open)
    {
        isBonusPopupOpen = open;
        if (inputController != null)
            inputController.SetInteractionEnabled(CanInteract);
    }

    public bool CheckBonusWord(string word)
    {
        if (validDictionary.Contains(word) && !foundBonusWords.Contains(word))
        {
            ResetIdleProgressTimer();
            foundBonusWords.Add(word);
            PlayerProfile.IncrementBonusWord();
            PlayerProfile.RecordDailyBonusWord();
            currentCombo++;
            if (currentCombo > maxCombo) maxCombo = currentCombo;

            AddCoins(bonusCoinReward);
            RectTransform target = coinText != null ? coinText.rectTransform : null;
            GameVFX.SpawnCoinBurst(this, boardController != null ? boardController.transform.position : Vector3.zero, target, 5);
            SaveLevelProgress();
            if (uiPolish != null) uiPolish.UpdateBonusJar(foundBonusWords.Count, pulse: true);

            ShowToast($"Từ ẩn: {word}  +{bonusCoinReward} vàng!", UITheme.GoldSoft);

            if (SoundManager.instance != null) SoundManager.instance.PlayCoin();

            Debug.Log($"🎉 TỪ ẨN: {word} | +{bonusCoinReward} Vàng!");
            return true;
        }
        else if (foundBonusWords.Contains(word))
        {
            ShowToast("Từ ẩn này đã được tìm rồi!", new Color(0.55f, 0.88f, 1f));
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            Debug.Log($"Từ '{word}' này bạn đã tìm ra rồi!");
            return true;
        }

        Debug.Log($"Sai: '{word}' không có trong từ điển.");
        return false;
    }

    // ---- HÀM TẮT HƯỚNG DẪN ----
    public void HideHintTutorial()
    {
        if (hintTutorialObj != null)
            hintTutorialObj.SetActive(false);
    }

    // ---- CẦU NỐI ĐIỀU KHIỂN ÂM THANH MỚI ----
    public void ToggleBGM()
    {
        if (SoundManager.instance != null)
        {
            SoundManager.instance.ToggleBGM();
            UpdateAudioUI();
        }
    }

    public void ToggleSFX()
    {
        if (SoundManager.instance != null)
        {
            SoundManager.instance.ToggleSFX();
            UpdateAudioUI();
        }
    }

    public void UpdateAudioUI()
    {
        if (SoundManager.instance != null)
        {
            if (bgmButtonImage != null)
            {
                Sprite onSp = UITheme.LoadProSprite("btn_circle_music_on");
                Sprite offSp = UITheme.LoadProSprite("btn_circle_music_off");
                if (onSp != null && offSp != null)
                {
                    bgmButtonImage.sprite = SoundManager.instance.isBgmMuted ? offSp : onSp;
                    bgmButtonImage.color = Color.white;
                }
                else
                {
                    bgmButtonImage.color = SoundManager.instance.isBgmMuted ? UITheme.MutedTint : Color.white;
                }
            }

            if (sfxButtonImage != null)
            {
                Sprite onSp = UITheme.LoadProSprite("icon_sfx_on");
                Sprite offSp = UITheme.LoadProSprite("icon_sfx_off");
                if (onSp != null && offSp != null)
                {
                    sfxButtonImage.sprite = SoundManager.instance.isSfxMuted ? offSp : onSp;
                    sfxButtonImage.color = Color.white;
                }
                else
                {
                    sfxButtonImage.color = SoundManager.instance.isSfxMuted ? UITheme.MutedTint : Color.white;
                }
            }
        }
    }

    public void RegisterToast(TextMeshProUGUI label, CanvasGroup group)
    {
        toastText = label;
        toastGroup = group;
        if (toastGroup != null) toastGroup.alpha = 0f;
    }

    public void ShowToast(string message, Color color, string spokenWord = null)
    {
        if (toastText == null || toastGroup == null)
        {
            Debug.Log(message);
            return;
        }

        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ShowToastRoutine(message, color, spokenWord));
    }

    IEnumerator ShowToastRoutine(string message, Color color, string spokenWord)
    {
        if (uiPolish != null) uiPolish.SetToastWord(spokenWord);
        toastText.text = message;
        toastText.color = color;
        toastGroup.alpha = 0f;
        toastGroup.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        float elapsed = 0f;
        while (elapsed < 0.18f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.18f);
            toastGroup.alpha = t;
            toastGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, t);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(spokenWord == null ? 1.35f : 3.5f);
        elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            toastGroup.alpha = 1f - Mathf.Clamp01(elapsed / 0.25f);
            yield return null;
        }
        toastGroup.alpha = 0f;
        if (uiPolish != null) uiPolish.SetToastWord(null);
        toastRoutine = null;
    }
}
