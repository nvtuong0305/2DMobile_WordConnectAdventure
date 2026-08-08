using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    public BoardController boardController;
    public InputController inputController;

    // --- BIẾN MỚI: NHẬN FILE DỮ LIỆU JSON ---
    [Header("Level Data")]
    public TextAsset levelDatabaseFile;
    // ----------------------------------------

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

    private List<LevelData> allLevels;
    private int currentLevelIndex = 0;
    private int totalWords = 0;
    private int foundWords = 0;

    void Start()
    {
        // --- LOGIC MỚI: ĐỌC DỮ LIỆU TỪ JSON ---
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
        // --------------------------------------

        if (winPanel != null) winPanel.SetActive(false);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(LoadNextLevel);

        currentLevelIndex = PlayerPrefs.GetInt("SelectedLevel", 0);

        currentCoins = PlayerPrefs.GetInt("Coins", 100);
        UpdateCoinUI();

        LoadLevel(currentLevelIndex);
    }

    void LoadLevel(int index)
    {
        int worldIndex = index / 10;

        if (worldIndex >= worldBackgrounds.Length)
        {
            worldIndex = worldBackgrounds.Length - 1;
        }

        if (gameplayBackground != null && worldBackgrounds.Length > 0)
        {
            gameplayBackground.sprite = worldBackgrounds[worldIndex];
        }

        if (index >= allLevels.Count)
        {
            Debug.Log("🎊 Đã chơi hết tất cả màn!");
            return;
        }

        if (winPanel != null) winPanel.SetActive(false);

        LevelData level = allLevels[index];
        foundWords = 0;
        totalWords = level.words.Count;

        boardController.BuildBoard(level);
        inputController.SetupLetters(level.levelLetters);

        Debug.Log($"▶ Bắt đầu màn {index + 1} — cần tìm {totalWords} từ");
    }

    public void OnWordFound(string word)
    {
        foundWords++;
        Debug.Log($"✅ Tìm được: {word} ({foundWords}/{totalWords})");

        if (foundWords >= totalWords)
            ShowWinPanel();
    }

    void ShowWinPanel()
    {
        if (winPanel != null)
        {
            winPanel.SetActive(true);
            if (winConfetti != null) winConfetti.Play();
            AddCoins(10);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
            if (winText != null)
                winText.text = $"Bạn đã hoàn thành\nmàn {currentLevelIndex + 1}!";

            int nextLevel = currentLevelIndex + 1;
            int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 0);

            if (nextLevel > unlockedLevel)
            {
                PlayerPrefs.SetInt("UnlockedLevel", nextLevel);
                PlayerPrefs.Save();
            }
        }
    }

    public void UpdateCoinUI()
    {
        if (coinText != null) coinText.text = currentCoins.ToString();
    }

    public void AddCoins(int amount)
    {
        currentCoins += amount;
        PlayerPrefs.SetInt("Coins", currentCoins);
        UpdateCoinUI();
    }

    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            PlayerPrefs.SetInt("Coins", currentCoins);
            UpdateCoinUI();
            return true;
        }
        return false;
    }

    void LoadNextLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("LevelSelection");
    }

    public void PauseGame()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void ResumeGame()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void GoHome()
    {
        Time.timeScale = 1f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}