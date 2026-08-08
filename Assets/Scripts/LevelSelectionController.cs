using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Thêm thư viện UI để điều khiển Button

public class LevelSelectionController : MonoBehaviour
{
    public Button[] levelButtons; // Danh sách các nút trên bản đồ

    void Start()
    {
        // Lấy kỷ lục mở khóa từ bộ nhớ (mặc định là 0 - tức là chỉ mở màn 1)
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 0);

        // Duyệt qua tất cả các nút
        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (i <= unlockedLevel)
            {
                // Nếu nằm trong phạm vi đã mở khóa -> Cho phép bấm
                levelButtons[i].interactable = true;
            }
            else
            {
                // Nếu vượt quá kỷ lục -> Khóa nút lại
                levelButtons[i].interactable = false;
            }
        }
    }

    public void SelectLevel(int levelIndex)
    {
        PlayerPrefs.SetInt("SelectedLevel", levelIndex);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Gameplay");
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}