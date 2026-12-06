using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handcrafted Canvas-space visual juice effects: flying coin bursts, 4-point star sparkles,
/// expanding ripple halos, curved flying letter tiles, bonus jar arcs, combo callouts,
/// celebration confetti ribbons, and sequential animated win stars.
/// </summary>
public static class GameVFX
{
    public static void SpawnSparkles(MonoBehaviour host, Transform parent, Vector2 anchoredPos, Color tint, int count = 10)
    {
        SpawnStarSparkles(host, parent, anchoredPos, tint, count, 1f);
    }

    public static void SpawnStarSparkles(MonoBehaviour host, Transform parent, Vector2 anchoredPos, Color tint, int count = 8, float speedScale = 1f)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null) return;
        host.StartCoroutine(SparklesRoutine(parent, anchoredPos, tint, count, speedScale));
    }

    public static void SpawnSparklesWorld(MonoBehaviour host, Vector3 worldPos, Color tint, int count = 10)
    {
        if (host == null || !host.gameObject.activeInHierarchy) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 local = WorldToCanvasPos(rootRt, root.worldCamera, worldPos);
        host.StartCoroutine(SparklesRoutine(root.transform, local, tint, count, 1f));
    }

    public static void SpawnRippleRing(MonoBehaviour host, Transform parent, Vector2 anchoredPos, Color color, float startSize = 110f, float endSize = 195f, float duration = 0.30f)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null) return;
        host.StartCoroutine(RippleRingRoutine(parent, anchoredPos, color, startSize, endSize, duration));
    }

    public static void SpawnRippleRingWorld(MonoBehaviour host, Vector3 worldPos, Color color, float startSize = 110f, float endSize = 240f, float duration = 0.34f)
    {
        if (host == null || !host.gameObject.activeInHierarchy) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        Vector2 local = WorldToCanvasPos(root.transform as RectTransform, root.worldCamera, worldPos);
        host.StartCoroutine(RippleRingRoutine(root.transform, local, color, startSize, endSize, duration));
    }

    public static void SpawnTrailMote(MonoBehaviour host, Transform parent, Vector2 anchoredPos, Color color, bool fallingPetal = false)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null) return;
        host.StartCoroutine(TrailMoteRoutine(parent, anchoredPos, color, fallingPetal));
    }

    public static void SpawnFloatingText(MonoBehaviour host, Transform parent, Vector2 anchoredPos, string text, Color color)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null || string.IsNullOrEmpty(text)) return;
        host.StartCoroutine(FloatingTextRoutine(parent, anchoredPos, text, color, 34f, 0.92f));
    }

    public static void SpawnFloatingTextWorld(MonoBehaviour host, Vector3 worldPos, string text, Color color)
    {
        if (host == null || !host.gameObject.activeInHierarchy || string.IsNullOrEmpty(text)) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 local = WorldToCanvasPos(rootRt, root.worldCamera, worldPos);
        host.StartCoroutine(FloatingTextRoutine(root.transform, local, text, color, 34f, 0.92f));
    }

    public static void SpawnPraiseCallout(MonoBehaviour host, Transform parent, Vector2 anchoredPos, string text, Color tint)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null || string.IsNullOrEmpty(text)) return;
        host.StartCoroutine(PraiseCalloutRoutine(parent, anchoredPos, text, tint));
    }

    public static void SpawnFlyingLetterArc(MonoBehaviour host, Vector3 startWorldPos, Vector3 endWorldPos, char letter, float delay, System.Action onArrived)
    {
        if (host == null || !host.gameObject.activeInHierarchy)
        {
            onArrived?.Invoke();
            return;
        }
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null)
        {
            onArrived?.Invoke();
            return;
        }
        host.StartCoroutine(FlyingLetterArcRoutine(root, startWorldPos, endWorldPos, letter, delay, onArrived));
    }

    public static void SpawnBonusJarArc(MonoBehaviour host, Vector3 startWorldPos, RectTransform jarRect, int count = 5)
    {
        if (host == null || !host.gameObject.activeInHierarchy || jarRect == null) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        host.StartCoroutine(BonusJarArcRoutine(host, root, startWorldPos, jarRect, Mathf.Clamp(count, 3, 8)));
    }

    public static void SpawnConfettiBurst(MonoBehaviour host, Transform parent, int count = 42)
    {
        if (host == null || !host.gameObject.activeInHierarchy || parent == null) return;
        host.StartCoroutine(ConfettiBurstRoutine(parent, Mathf.Clamp(count, 16, 60)));
    }

    public static void SpawnCoinBurst(MonoBehaviour host, Vector3 startWorldPos, RectTransform targetCoinIcon, int count = 7)
    {
        if (host == null || !host.gameObject.activeInHierarchy) return;
        Canvas root = UITheme.FindRootCanvas(host);
        if (root == null) return;
        host.StartCoroutine(CoinBurstRoutine(host, root, startWorldPos, targetCoinIcon, Mathf.Clamp(count, 3, 14)));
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

    private static IEnumerator SparklesRoutine(Transform parent, Vector2 origin, Color tint, int count, float speedScale)
    {
        Sprite softSp = UITheme.LoadProSprite("particle_soft") ?? UITheme.FallbackCircleSprite;
        Sprite starSp = UITheme.StarSparkSprite ?? softSp;
        RectTransform[] items = new RectTransform[count];
        Image[] imgs = new Image[count];
        Vector2[] dirs = new Vector2[count];
        float[] spins = new float[count];

        for (int i = 0; i < count; i++)
        {
            bool useStar = (i % 2 == 0);
            GameObject go = UITheme.CreateImageObject("VFX_Spark", parent, useStar ? starSp : softSp, tint, false, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = origin;
            float sz = useStar ? Random.Range(24f, 40f) : Random.Range(14f, 26f);
            rt.sizeDelta = new Vector2(sz, sz);
            items[i] = rt;
            imgs[i] = go.GetComponent<Image>();

            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
            float spd = Random.Range(90f, 220f) * speedScale;
            dirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
            spins[i] = useStar ? Random.Range(-180f, 180f) : 0f;
        }

        const float dur = 0.46f;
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
                if (spins[i] != 0f)
                    items[i].localRotation = Quaternion.Euler(0f, 0f, spins[i] * t);
                Color c = tint;
                c.a = 1f - t;
                imgs[i].color = c;
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
            if (items[i] != null) Object.Destroy(items[i].gameObject);
    }

    private static IEnumerator RippleRingRoutine(Transform parent, Vector2 origin, Color color, float startSize, float endSize, float duration)
    {
        GameObject ring = UITheme.CreateImageObject("VFX_Ripple", parent, UITheme.RingSprite, color, false, false);
        RectTransform rt = ring.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = origin;
        rt.sizeDelta = new Vector2(startSize, startSize);
        Image img = ring.GetComponent<Image>();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (rt == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);
            float sz = Mathf.Lerp(startSize, endSize, ease);
            rt.sizeDelta = new Vector2(sz, sz);
            Color c = color;
            c.a = color.a * (1f - t);
            img.color = c;
            yield return null;
        }
        if (ring != null) Object.Destroy(ring);
    }

    private static IEnumerator TrailMoteRoutine(Transform parent, Vector2 origin, Color color, bool fallingPetal)
    {
        Sprite sp = fallingPetal
            ? (UITheme.LoadProSprite("particle_soft") ?? UITheme.FallbackCircleSprite)
            : (UITheme.StarSparkSprite ?? UITheme.FallbackCircleSprite);
        GameObject mote = UITheme.CreateImageObject("VFX_TrailMote", parent, sp, color, false, false);
        RectTransform rt = mote.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        Vector2 startPos = origin + new Vector2(Random.Range(-10f, 10f), Random.Range(-10f, 10f));
        rt.anchoredPosition = startPos;
        float sz = fallingPetal ? Random.Range(18f, 26f) : Random.Range(20f, 30f);
        rt.sizeDelta = new Vector2(sz, sz);
        Image img = mote.GetComponent<Image>();

        Vector2 drift = fallingPetal
            ? new Vector2(Random.Range(-32f, 32f), Random.Range(-65f, -32f))
            : new Vector2(Random.Range(-22f, 22f), Random.Range(16f, 42f));
        float spin = fallingPetal ? Random.Range(-240f, 240f) : Random.Range(-120f, 120f);
        float dur = fallingPetal ? 0.52f : 0.34f;
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (rt == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            Vector2 sway = fallingPetal ? new Vector2(Mathf.Sin(t * 7f + swayPhase) * 14f, 0f) : Vector2.zero;
            rt.anchoredPosition = startPos + drift * t + sway;
            float shrink = 1f - t * 0.72f;
            rt.localScale = fallingPetal ? new Vector3(1.1f * shrink, 0.7f * shrink, 1f) : Vector3.one * shrink;
            rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);
            Color c = color;
            c.a = color.a * (1f - t);
            img.color = c;
            yield return null;
        }
        if (mote != null) Object.Destroy(mote);
    }

    private static IEnumerator FloatingTextRoutine(Transform parent, Vector2 origin, string text, Color color, float fontSize, float dur)
    {
        TextMeshProUGUI lbl = UITheme.CreateText("VFX_FloatText", parent, text, fontSize, color);
        RectTransform rt = lbl.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = origin;
        rt.sizeDelta = new Vector2(460f, 64f);
        UITheme.AddShadow(lbl.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));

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

    private static IEnumerator PraiseCalloutRoutine(Transform parent, Vector2 origin, string text, Color tint)
    {
        TextMeshProUGUI lbl = UITheme.CreateText("VFX_Praise", parent, text, 46f, tint);
        RectTransform rt = lbl.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = origin;
        rt.sizeDelta = new Vector2(560f, 80f);
        UITheme.AddOutline(lbl.gameObject, new Color(0.24f, 0.10f, 0.02f, 0.92f), new Vector2(3f, -3f));
        UITheme.AddShadow(lbl.gameObject, new Color(0f, 0f, 0f, 0.65f), new Vector2(0f, -6f));

        const float dur = 0.88f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (lbl == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float scale = t < 0.22f
                ? Mathf.Lerp(0.45f, 1.18f, t / 0.22f)
                : (t < 0.38f ? Mathf.Lerp(1.18f, 1f, (t - 0.22f) / 0.16f) : 1f);
            rt.localScale = Vector3.one * scale;
            rt.anchoredPosition = origin + new Vector2(0f, 64f * Mathf.SmoothStep(0f, 1f, t));
            Color c = tint;
            c.a = t < 0.62f ? 1f : 1f - ((t - 0.62f) / 0.38f);
            lbl.color = c;
            yield return null;
        }

        if (lbl != null) Object.Destroy(lbl.gameObject);
    }

    private static IEnumerator FlyingLetterArcRoutine(Canvas root, Vector3 startWorldPos, Vector3 endWorldPos, char letter, float delay, System.Action onArrived)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        RectTransform rootRt = root.transform as RectTransform;
        Vector2 startLocal = WorldToCanvasPos(rootRt, root.worldCamera, startWorldPos);
        Vector2 endLocal = WorldToCanvasPos(rootRt, root.worldCamera, endWorldPos);

        // Sideways curve control point for organic flight
        Vector2 dir = endLocal - startLocal;
        Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
        float curveOffset = (startLocal.x >= 0f ? -1f : 1f) * Mathf.Clamp(dir.magnitude * 0.18f, 45f, 130f);
        Vector2 mid = (startLocal + endLocal) * 0.5f + perp * curveOffset + new Vector2(0f, 55f);

        Sprite tileSp = UITheme.LoadProSprite("tile_correct") ?? UITheme.LoadProSprite("letter_node_active") ?? UITheme.FallbackRoundedSprite;
        GameObject orb = UITheme.CreateImageObject("VFX_FlyLetter", root.transform, tileSp, Color.white, true, false);
        orb.transform.SetAsLastSibling();
        RectTransform rt = orb.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = startLocal;
        rt.sizeDelta = new Vector2(78f, 78f);
        UITheme.AddShadow(orb, new Color(0.18f, 0.08f, 0.01f, 0.42f), new Vector2(0f, -6f));

        TextMeshProUGUI txt = UITheme.CreateText("Char", orb.transform, char.ToUpper(letter).ToString(), 40f, UITheme.WoodDark);
        UITheme.Stretch(txt.rectTransform, 4f);

        const float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (rt == null)
            {
                onArrived?.Invoke();
                yield break;
            }
            elapsed += Time.unscaledDeltaTime;
            float rawT = Mathf.Clamp01(elapsed / dur);
            float t = rawT * rawT * (3f - 2f * rawT);
            float omt = 1f - t;
            rt.anchoredPosition = (omt * omt) * startLocal + (2f * omt * t) * mid + (t * t) * endLocal;
            float s = Mathf.Lerp(1.06f, 0.88f, t) + 0.18f * Mathf.Sin(t * Mathf.PI);
            rt.localScale = Vector3.one * s;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) * 14f);
            yield return null;
        }

        if (orb != null) Object.Destroy(orb);
        onArrived?.Invoke();
    }

    private static IEnumerator BonusJarArcRoutine(MonoBehaviour host, Canvas root, Vector3 startWorldPos, RectTransform jarRect, int count)
    {
        RectTransform rootRt = root.transform as RectTransform;
        Vector2 startLocal = WorldToCanvasPos(rootRt, root.worldCamera, startWorldPos);
        Vector2 endLocal = WorldToCanvasPos(rootRt, root.worldCamera, jarRect.position);

        Sprite sparkSp = UITheme.StarSparkSprite ?? UITheme.FallbackCircleSprite;
        for (int i = 0; i < count; i++)
        {
            Vector2 mid = (startLocal + endLocal) * 0.5f + new Vector2(Random.Range(-110f, 40f), Random.Range(40f, 140f));
            GameObject mote = UITheme.CreateImageObject($"VFX_JarArc_{i}", root.transform, sparkSp, UITheme.GoldSoft, false, false);
            mote.transform.SetAsLastSibling();
            RectTransform rt = mote.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = startLocal;
            rt.sizeDelta = new Vector2(34f, 34f);
            host.StartCoroutine(JarMoteFlight(rt, startLocal, mid, endLocal, i * 0.045f));
        }
        yield break;
    }

    private static IEnumerator JarMoteFlight(RectTransform rt, Vector2 start, Vector2 mid, Vector2 end, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        const float dur = 0.46f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (rt == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float omt = 1f - t;
            rt.anchoredPosition = (omt * omt) * start + (2f * omt * t) * mid + (t * t) * end;
            rt.localRotation = Quaternion.Euler(0f, 0f, t * 360f);
            rt.localScale = Vector3.one * (0.75f + 0.45f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        if (rt != null) Object.Destroy(rt.gameObject);
    }

    private static IEnumerator ConfettiBurstRoutine(Transform parent, int count)
    {
        Color[] palette =
        {
            new Color(1f, 0.80f, 0.22f, 1f),
            new Color(0.24f, 0.86f, 0.52f, 1f),
            new Color(0.98f, 0.42f, 0.44f, 1f),
            new Color(0.32f, 0.76f, 0.98f, 1f),
            new Color(0.76f, 0.48f, 0.96f, 1f),
            new Color(1f, 0.96f, 0.84f, 1f)
        };

        RectTransform[] pieces = new RectTransform[count];
        Image[] imgs = new Image[count];
        Vector2[] pos = new Vector2[count];
        Vector2[] vel = new Vector2[count];
        float[] spinSpeed = new float[count];
        float[] flutterPhase = new float[count];

        Sprite ribbonSp = UITheme.FallbackRoundedSprite;
        for (int i = 0; i < count; i++)
        {
            Color col = palette[i % palette.Length];
            GameObject go = UITheme.CreateImageObject($"VFX_Confetti_{i}", parent, ribbonSp, col, true, false);
            go.transform.SetAsLastSibling();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            float w = Random.Range(14f, 22f);
            float h = Random.Range(24f, 38f);
            rt.sizeDelta = new Vector2(w, h);

            pos[i] = new Vector2(Random.Range(-180f, 180f), Random.Range(320f, 480f));
            rt.anchoredPosition = pos[i];
            vel[i] = new Vector2(Random.Range(-420f, 420f), Random.Range(180f, 520f));
            spinSpeed[i] = Random.Range(-360f, 360f);
            flutterPhase[i] = Random.Range(0f, Mathf.PI * 2f);

            pieces[i] = rt;
            imgs[i] = go.GetComponent<Image>();
        }

        const float dur = 2.15f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / dur);

            for (int i = 0; i < count; i++)
            {
                if (pieces[i] == null) continue;
                vel[i].y -= 780f * dt;
                vel[i].x *= Mathf.Pow(0.65f, dt);
                pos[i] += vel[i] * dt;
                pos[i].x += Mathf.Sin(elapsed * 6f + flutterPhase[i]) * 55f * dt;

                pieces[i].anchoredPosition = pos[i];
                pieces[i].localRotation = Quaternion.Euler(0f, 0f, spinSpeed[i] * elapsed);
                float flip = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(elapsed * 8f + flutterPhase[i]));
                pieces[i].localScale = new Vector3(flip, 1f, 1f);

                Color c = imgs[i].color;
                c.a = t < 0.72f ? 1f : 1f - ((t - 0.72f) / 0.28f);
                imgs[i].color = c;
            }
            yield return null;
        }

        for (int i = 0; i < count; i++)
            if (pieces[i] != null) Object.Destroy(pieces[i].gameObject);
    }

    private static IEnumerator CoinBurstRoutine(MonoBehaviour host, Canvas root, Vector3 startWorldPos, RectTransform targetCoinIcon, int count)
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
            if (host != null && host.gameObject.activeInHierarchy)
                host.StartCoroutine(CoinFlight(rt, targetCoinIcon, startLocal, scatter, endLocal, i * 0.045f));
            else if (rt != null)
                Object.Destroy(rt.gameObject);
        }
        yield break;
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
                float s = t < 0.7f ? Mathf.Lerp(0f, 1.18f * targetScale, t / 0.7f) : Mathf.Lerp(1.18f * targetScale, targetScale, (t - 0.7f) / 0.3f);
                stars[i].transform.localScale = Vector3.one * s;
                yield return null;
            }
            stars[i].transform.localScale = Vector3.one * targetScale;
            if (i < earnedCount)
            {
                RectTransform rt = stars[i].rectTransform;
                SpawnStarSparkles(stars[i].GetComponentInParent<MonoBehaviour>(), rt.parent, rt.anchoredPosition, UITheme.GoldSoft, 9, 0.9f);
            }
            yield return new WaitForSecondsRealtime(0.09f);
        }
    }
}
