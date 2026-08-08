using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections; // Thư viện bắt buộc để dùng hiệu ứng mờ dần (Coroutine)

public class MainMenuController : MonoBehaviour
{
    public CanvasGroup fadeGroup; // Nơi gắn bức màn đen
    public float fadeDuration = 0.5f; // Thời gian chuyển cảnh (0.5 giây)

    public void PlayGame()
    {
        // Thay vì load cảnh ngay lập tức, ta sẽ gọi hiệu ứng làm đen màn hình
        StartCoroutine(FadeAndLoadScene("Gameplay"));
    }

    IEnumerator FadeAndLoadScene(string sceneName)
    {
        // 1. Bật chặn tương tác để người chơi không bấm đúp nút Play được nữa
        fadeGroup.blocksRaycasts = true;

        // 2. Từ từ tăng độ đục (Alpha) của bức màn từ 0 lên 1
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeGroup.alpha = Mathf.Clamp01(elapsedTime / fadeDuration);
            yield return null; // Chờ đến khung hình tiếp theo rồi lặp lại
        }

        // 3. Khi màn hình đã đen kịt, tiến hành load màn chơi
        SceneManager.LoadScene(sceneName);
    }
}