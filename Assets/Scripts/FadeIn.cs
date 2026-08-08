using UnityEngine;
using System.Collections;

public class FadeIn : MonoBehaviour
{
    public CanvasGroup fadeGroup;
    public float fadeDuration = 0.5f;

    void Start()
    {
        // Ngay khi vừa load màn chơi, lập tức làm sáng màn hình
        StartCoroutine(FadeOutRoutine());
    }

    IEnumerator FadeOutRoutine()
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            // Giảm dần Alpha từ 1 về 0
            fadeGroup.alpha = 1f - Mathf.Clamp01(elapsedTime / fadeDuration);
            yield return null;
        }

        // Khi màn hình đã sáng hoàn toàn, tắt chặn tương tác để người chơi có thể vuốt chữ
        fadeGroup.blocksRaycasts = false;
    }
}