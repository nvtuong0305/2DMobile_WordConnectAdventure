using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Crisp Canvas-space visual juice effects: flying coin bursts, tile sparkle explosions,
/// floating reward popups, and sequential animated win stars.
/// </summary>
public static class GameVFX
{
    public static void SpawnSparkles(MonoBehaviour host, Transform parent, Vector2 anchoredPos, Color tint, int count = 10)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null) return;
        host.StartCoroutine(SparklesRoutine(parent, anchoredPos, tint, count));
    }

    public static void SpawnSparklesWorld(MonoBehaviour host, Vector3 worldPos, Color tint, int count = 10)
    {
        if (host == null || !host.gameObject.activeInHierarchy) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 local = WorldToCanvasPos(rootRt, root.worldCamera, worldPos);
        host.StartCoroutine(SparklesRoutine(root.transform, local, tint, count));
    }

    public static void SpawnFloatingText(MonoBehaviour host, Transform parent, Vector2 anchoredPos, string text, Color color)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null || string.IsNullOrEmpty(text)) return;
        host.StartCoroutine(FloatingTextRoutine(parent, anchoredPos, text, color));
    }

    public static void SpawnFloatingTextWorld(MonoBehaviour host, Vector3 worldPos, string text, Color color)
    {
        if (host == null || !host.gameObject.activeInHierarchy || string.IsNullOrEmpty(text)) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 local = WorldToCanvasPos(rootRt, root.worldCamera, worldPos);
        host.StartCoroutine(FloatingTextRoutine(root.transform, local, text, color));
    }

    public static void SpawnCoinBurst(MonoBehaviour host, Vector3 startWorldPos, RectTransform targetCoinIcon, int count = 7)
    {
        if (host == null || !host.gameObject.activeInHierarchy) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        host.StartCoroutine(CoinBurstRoutine(root, startWorldPos, targetCoinIcon, Mathf.Clamp(count, 3, 14)));
    }

    public static void AnimateWinStars(MonoBehaviour host, Image[] stars, int earnedCount)
    {
        if (host == null || !host.gameObject.activeInHierarchy || stars == null) return;
        host.StartCoroutine(WinStarsRoutine(stars, earnedCount));
    }

    private static Vector2 WorldToCanvasPos(RectTransform rootRect, Camera cam, Vector3 worldPos)
    {
        if (rootRect == null) return Vector2.zero;
        Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screenPt, cam, out Vector2 local);
        return local;
    }

    private static IEnumerator SparklesRoutine(Transform parent, Vector2 origin, Color tint, int count)
    {
        Sprite softSp = UITheme.LoadProSprite("particle_soft") ?? UITheme.FallbackCircleSprite;
        RectTransform[] items = new RectTransform[count];
        Image[] imgs = new Image[count];
        Vector2[] dirs = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            GameObject go = UITheme.CreateImageObject("VFX_Spark", parent, softSp, tint, false, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = origin;
            float sz = Random.Range(16f, 30f);
            rt.sizeDelta = new Vector2(sz, sz);
            items[i] = rt;
            imgs[i] = go.GetComponent<Image>();

            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            float spd = Random.Range(95f, 220f);
            dirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
        }

        const float dur = 0.48f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float ease = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < count; i++)
            {
                if (items[i] == null) continue;
                items[i].anchoredPosition = origin + dirs[i] * ease;
                items[i].localScale = Vector3.one * (1f - t * 0.65f);
                Color c = tint;
                c.a = 1f - t;
                imgs[i].color = c;
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
            if (items[i] != null) Object.Destroy(items[i].gameObject);
    }

    private static IEnumerator FloatingTextRoutine(Transform parent, Vector2 origin, string text, Color color)
    {
        TextMeshProUGUI lbl = UITheme.CreateText("VFX_FloatText", parent, text, 34f, color);
        RectTransform rt = lbl.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = origin;
        rt.sizeDelta = new Vector2(460f, 64f);
        UITheme.AddShadow(lbl.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));

        const float dur = 0.92f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (lbl == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            rt.anchoredPosition = origin + new Vector2(0f, 96f * Mathf.SmoothStep(0f, 1f, t));
            Color c = color;
            c.a = t < 0.65f ? 1f : 1f - ((t - 0.65f) / 0.35f);
            lbl.color = c;
            yield return null;
        }

        if (lbl != null) Object.Destroy(lbl.gameObject);
    }

    private static IEnumerator CoinBurstRoutine(Canvas root, Vector3 startWorldPos, RectTransform targetCoinIcon, int count)
    {
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 startLocal = WorldToCanvasPos(rootRt, root.worldCamera, startWorldPos);
        Vector2 endLocal = targetCoinIcon != null
            ? WorldToCanvasPos(rootRt, root.worldCamera, targetCoinIcon.position)
            : new Vector2(-380f, 820f);

        Sprite coinSp = UITheme.LoadProSprite("icon_coin") ?? UITheme.FallbackCircleSprite;
        for (int i = 0; i < count; i++)
        {
            Vector2 scatter = startLocal + new Vector2(Random.Range(-70f, 70f), Random.Range(-45f, 45f));
            GameObject coin = UITheme.CreateImageObject($"VFX_Coin_{i}", root.transform, coinSp, Color.white, false, false);
            coin.transform.SetAsLastSibling();
            RectTransform rt = coin.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = startLocal;
            rt.sizeDelta = new Vector2(48f, 48f);
            coin.GetComponent<Image>().preserveAspect = true;
            root.GetComponent<MonoBehaviour>(); // Root exists; run per-coin motion below via helper
            MoveSingleCoin(root, rt, targetCoinIcon, startLocal, scatter, endLocal, i * 0.045f);
        }
        yield break;
    }

    private static void MoveSingleCoin(Canvas root, RectTransform rt, RectTransform targetCoinIcon, Vector2 start, Vector2 mid, Vector2 end, float delay)
    {
        MonoBehaviour runner = root.GetComponentInChildren<MonoBehaviour>();
        if (runner != null && runner.gameObject.activeInHierarchy)
            runner.StartCoroutine(CoinFlight(rt, targetCoinIcon, start, mid, end, delay));
        else if (rt != null)
            Object.Destroy(rt.gameObject);
    }

    private static IEnumerator CoinFlight(RectTransform rt, RectTransform targetCoinIcon, Vector2 start, Vector2 mid, Vector2 end, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        float elapsed = 0f;
        const float dur = 0.56f;
        while (elapsed < dur)
        {
            if (rt == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float omt = 1f - t;
            Vector2 pos = (omt * omt) * start + (2f * omt * t) * mid + (t * t) * end;
            rt.anchoredPosition = pos;
            rt.localScale = Vector3.one * (0.72f + 0.36f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        if (rt != null) Object.Destroy(rt.gameObject);
        if (targetCoinIcon != null)
            targetCoinIcon.localScale = Vector3.one * 1.15f;
        yield return new WaitForSecondsRealtime(0.06f);
        if (targetCoinIcon != null)
            targetCoinIcon.localScale = Vector3.one;
    }

    private static IEnumerator WinStarsRoutine(Image[] stars, int earnedCount)
    {
        for (int i = 0; i < stars.Length; i++)
            if (stars[i] != null) stars[i].transform.localScale = Vector3.zero;

        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null) continue;
            float targetScale = i < earnedCount ? 1f : 0.85f;
            float elapsed = 0f;
            const float dur = 0.24f;
            while (elapsed < dur)
            {
                if (stars[i] == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float bounce = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.18f;
                float s = t < 0.7f ? Mathf.Lerp(0f, 1.18f * targetScale, t / 0.7f) : Mathf.Lerp(1.18f * targetScale, targetScale, (t - 0.7f) / 0.3f);
                stars[i].transform.localScale = Vector3.one * s;
                yield return null;
            }
            stars[i].transform.localScale = Vector3.one * targetScale;
            if (i < earnedCount)
            {
                RectTransform rt = stars[i].rectTransform;
                SpawnSparkles(stars[i].GetComponentInParent<MonoBehaviour>(), rt.parent, rt.anchoredPosition, UITheme.GoldSoft, 7);
            }
            yield return new WaitForSecondsRealtime(0.09f);
        }
    }
}
