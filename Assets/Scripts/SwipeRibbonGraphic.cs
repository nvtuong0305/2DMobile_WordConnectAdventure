using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum SwipeOutcome
{
    Cancel = 0,
    Correct = 1,
    Bonus = 2,
    Duplicate = 3,
    Wrong = 4
}

/// <summary>
/// Handcrafted Canvas-space swipe ribbon with smooth spring-damped pointer tracking,
/// rounded joints, antialiased feathered edges, outer halo, traveling highlight shimmer,
/// and expressive release feedback (glow burst, recoil shake, fade).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class SwipeRibbonGraphic : MaskableGraphic
{
    private readonly List<Vector2> anchorPoints = new List<Vector2>();
    private readonly List<Vector2> outcomePoints = new List<Vector2>();
    private readonly List<Vector2> renderPoints = new List<Vector2>();
    private readonly List<float> cumLengths = new List<float>();

    private bool isDragging;
    private bool hasPointer;
    private Vector2 targetPointerPos;
    private Vector2 smoothPointerPos;

    private Color themeStartColor = new Color(1f, 0.72f, 0.16f, 0.96f);
    private Color themeEndColor = new Color(1f, 0.48f, 0.14f, 0.96f);
    private bool feverMode;

    private bool playingOutcome;
    private float outcomeAlpha = 1f;
    private float outcomeWidthMult = 1f;
    private Vector2 outcomeOffset = Vector2.zero;
    private Color? outcomeOverrideColor;
    private Coroutine outcomeRoutine;

    private RectTransform fingerHaloRect;
    private Image fingerHaloImage;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        color = Color.white;
        EnsureFingerHalo();
    }

    void EnsureFingerHalo()
    {
        if (fingerHaloRect != null) return;
        Transform existing = transform.Find("FingerHalo");
        if (existing != null)
        {
            fingerHaloRect = existing as RectTransform;
            fingerHaloImage = existing.GetComponent<Image>();
            return;
        }
        GameObject halo = UITheme.CreateImageObject("FingerHalo", transform, UITheme.GlowOrbSprite, new Color(1f, 0.85f, 0.40f, 0f), false, false);
        fingerHaloRect = halo.GetComponent<RectTransform>();
        fingerHaloRect.anchorMin = fingerHaloRect.anchorMax = new Vector2(0.5f, 0.5f);
        fingerHaloRect.pivot = new Vector2(0.5f, 0.5f);
        fingerHaloRect.sizeDelta = new Vector2(68f, 68f);
        fingerHaloImage = halo.GetComponent<Image>();
        halo.SetActive(false);
    }

    public void SetPalette(Color start, Color end, bool fever)
    {
        themeStartColor = start;
        themeEndColor = end;
        feverMode = fever;
        SetVerticesDirty();
    }

    public void BeginDrag(Vector2 firstAnchor, Vector2 initialPointerLocal)
    {
        if (outcomeRoutine != null)
        {
            StopCoroutine(outcomeRoutine);
            outcomeRoutine = null;
        }
        playingOutcome = false;
        outcomeAlpha = 1f;
        outcomeWidthMult = 1f;
        outcomeOffset = Vector2.zero;
        outcomeOverrideColor = null;
        outcomePoints.Clear();

        anchorPoints.Clear();
        anchorPoints.Add(firstAnchor);
        isDragging = true;
        hasPointer = true;
        targetPointerPos = initialPointerLocal;
        smoothPointerPos = firstAnchor;
        EnsureFingerHalo();
        if (fingerHaloRect != null)
        {
            fingerHaloRect.gameObject.SetActive(true);
            fingerHaloRect.anchoredPosition = firstAnchor;
        }
        SetVerticesDirty();
    }

    public void SetAnchorsAndPointer(List<Vector2> anchors, Vector2 pointerLocal)
    {
        if (playingOutcome)
        {
            if (outcomeRoutine != null)
            {
                StopCoroutine(outcomeRoutine);
                outcomeRoutine = null;
            }
            playingOutcome = false;
            outcomeAlpha = 1f;
            outcomeWidthMult = 1f;
            outcomeOffset = Vector2.zero;
            outcomeOverrideColor = null;
        }

        anchorPoints.Clear();
        if (anchors != null)
        {
            for (int i = 0; i < anchors.Count; i++)
                anchorPoints.Add(anchors[i]);
        }

        isDragging = anchorPoints.Count > 0;
        hasPointer = isDragging;
        targetPointerPos = pointerLocal;
        if (anchorPoints.Count == 1 && (smoothPointerPos - anchorPoints[0]).sqrMagnitude > 22500f)
            smoothPointerPos = anchorPoints[0];

        SetVerticesDirty();
    }

    public void ClearImmediate()
    {
        if (outcomeRoutine != null)
        {
            StopCoroutine(outcomeRoutine);
            outcomeRoutine = null;
        }
        isDragging = false;
        hasPointer = false;
        playingOutcome = false;
        anchorPoints.Clear();
        outcomePoints.Clear();
        if (fingerHaloRect != null) fingerHaloRect.gameObject.SetActive(false);
        SetVerticesDirty();
    }

    public void PlayOutcome(SwipeOutcome outcome)
    {
        isDragging = false;
        hasPointer = false;
        if (fingerHaloRect != null) fingerHaloRect.gameObject.SetActive(false);

        outcomePoints.Clear();
        for (int i = 0; i < anchorPoints.Count; i++)
            outcomePoints.Add(anchorPoints[i]);
        anchorPoints.Clear();

        if (outcomePoints.Count < 2 || !gameObject.activeInHierarchy)
        {
            ClearImmediate();
            return;
        }

        if (outcomeRoutine != null) StopCoroutine(outcomeRoutine);
        outcomeRoutine = StartCoroutine(OutcomeRoutine(outcome));
    }

    IEnumerator OutcomeRoutine(SwipeOutcome outcome)
    {
        playingOutcome = true;
        float duration = outcome == SwipeOutcome.Wrong ? 0.28f : (outcome == SwipeOutcome.Cancel ? 0.12f : 0.24f);
        float elapsed = 0f;

        Color? overrideCol = null;
        if (outcome == SwipeOutcome.Correct) overrideCol = new Color(0.28f, 0.94f, 0.56f, 1f);
        else if (outcome == SwipeOutcome.Bonus) overrideCol = new Color(1f, 0.84f, 0.22f, 1f);
        else if (outcome == SwipeOutcome.Duplicate) overrideCol = new Color(0.36f, 0.86f, 1f, 1f);
        else if (outcome == SwipeOutcome.Wrong) overrideCol = new Color(0.98f, 0.34f, 0.32f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            outcomeOverrideColor = overrideCol;
            if (outcome == SwipeOutcome.Wrong)
            {
                float shake = Mathf.Sin(t * Mathf.PI * 5f) * 14f * (1f - t);
                outcomeOffset = new Vector2(shake, 0f);
                outcomeWidthMult = Mathf.Lerp(1.05f, 0.45f, t);
                outcomeAlpha = 1f - t * t;
            }
            else if (outcome == SwipeOutcome.Correct || outcome == SwipeOutcome.Bonus)
            {
                outcomeOffset = Vector2.zero;
                outcomeWidthMult = 1f + 0.32f * Mathf.Sin(t * Mathf.PI * 0.7f);
                outcomeAlpha = t < 0.25f ? 1f : 1f - ((t - 0.25f) / 0.75f);
            }
            else
            {
                outcomeOffset = Vector2.zero;
                outcomeWidthMult = Mathf.Lerp(1f, 0.7f, t);
                outcomeAlpha = 1f - t;
            }

            SetVerticesDirty();
            yield return null;
        }

        playingOutcome = false;
        outcomePoints.Clear();
        outcomeOffset = Vector2.zero;
        outcomeWidthMult = 1f;
        outcomeAlpha = 1f;
        outcomeOverrideColor = null;
        outcomeRoutine = null;
        SetVerticesDirty();
    }

    void Update()
    {
        if (isDragging && hasPointer)
        {
            float followSpeed = Mathf.Min(1f, Time.unscaledDeltaTime * 34f);
            smoothPointerPos = Vector2.Lerp(smoothPointerPos, targetPointerPos, followSpeed);

            if (fingerHaloRect != null && fingerHaloImage != null)
            {
                fingerHaloRect.anchoredPosition = smoothPointerPos;
                float pulse = 62f + 10f * Mathf.Sin(Time.unscaledTime * 10f);
                fingerHaloRect.sizeDelta = new Vector2(pulse, pulse);
                Color haloCol = feverMode ? new Color(1f, 0.56f, 0.24f, 0.68f) : Color.Lerp(themeEndColor, Color.white, 0.35f);
                haloCol.a = feverMode ? 0.65f : 0.48f;
                fingerHaloImage.color = haloCol;
            }

            // Redraw continuously while dragging to keep specular pulse and pointer smoothing fluid
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        renderPoints.Clear();

        if (playingOutcome && outcomePoints.Count >= 2)
        {
            for (int i = 0; i < outcomePoints.Count; i++)
                renderPoints.Add(outcomePoints[i] + outcomeOffset);
        }
        else if (isDragging && anchorPoints.Count >= 1)
        {
            for (int i = 0; i < anchorPoints.Count; i++)
                renderPoints.Add(anchorPoints[i]);
            Vector2 last = anchorPoints[anchorPoints.Count - 1];
            if ((smoothPointerPos - last).sqrMagnitude > 9f)
                renderPoints.Add(smoothPointerPos);
        }

        if (renderPoints.Count < 2) return;

        cumLengths.Clear();
        float totalLen = 0f;
        cumLengths.Add(0f);
        for (int i = 1; i < renderPoints.Count; i++)
        {
            totalLen += Vector2.Distance(renderPoints[i - 1], renderPoints[i]);
            cumLengths.Add(totalLen);
        }
        if (totalLen < 1f) return;

        Color activeStart = outcomeOverrideColor ?? (feverMode ? new Color(1f, 0.80f, 0.24f, 1f) : themeStartColor);
        Color activeEnd = outcomeOverrideColor ?? (feverMode ? new Color(1f, 0.34f, 0.42f, 1f) : themeEndColor);
        float pulseScale = (feverMode ? 1.12f : 1f) * outcomeWidthMult;

        // 1. Outer soft warm glow halo ribbon (feathered to 0 alpha at outer edge)
        DrawFeatheredRibbon(vh, renderPoints, cumLengths, totalLen, 21f * pulseScale, 12f * pulseScale,
            activeStart, activeEnd, 0.24f * outcomeAlpha, shimmer: false);

        // 2. Main satin core ribbon with crisp feathered anti-aliased edge
        DrawFeatheredRibbon(vh, renderPoints, cumLengths, totalLen, 9.6f * pulseScale, 2.2f,
            activeStart, activeEnd, 0.96f * outcomeAlpha, shimmer: false);

        // 3. Inner bright traveling specular shimmer filament
        Color shineStart = Color.Lerp(activeStart, Color.white, 0.72f);
        Color shineEnd = Color.Lerp(activeEnd, new Color(1f, 0.97f, 0.82f, 1f), 0.78f);
        DrawFeatheredRibbon(vh, renderPoints, cumLengths, totalLen, 3.2f * pulseScale, 1.4f,
            shineStart, shineEnd, 0.82f * outcomeAlpha, shimmer: true);
    }

    void DrawFeatheredRibbon(
        VertexHelper vh,
        List<Vector2> pts,
        List<float> lengths,
        float totalLen,
        float coreHalfWidth,
        float featherWidth,
        Color colStart,
        Color colEnd,
        float maxAlpha,
        bool shimmer)
    {
        float outerHalfWidth = coreHalfWidth + featherWidth;
        float timeVal = Time.unscaledTime;

        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector2 a = pts[i];
            Vector2 b = pts[i + 1];
            Vector2 delta = b - a;
            float segLen = delta.magnitude;
            if (segLen < 0.01f) continue;

            Vector2 dir = delta / segLen;
            Vector2 normal = new Vector2(-dir.y, dir.x);

            float t0 = lengths[i] / totalLen;
            float t1 = lengths[i + 1] / totalLen;

            // Gentle artistic taper toward active fingertip
            float taper0 = 1f - 0.18f * t0;
            float taper1 = 1f - 0.26f * t1;

            float cW0 = coreHalfWidth * taper0;
            float oW0 = outerHalfWidth * taper0;
            float cW1 = coreHalfWidth * taper1;
            float oW1 = outerHalfWidth * taper1;

            float a0 = maxAlpha;
            float a1 = maxAlpha;
            if (shimmer)
            {
                float wave0 = 0.55f + 0.45f * Mathf.Sin(lengths[i] * 0.032f - timeVal * 9.5f);
                float wave1 = 0.55f + 0.45f * Mathf.Sin(lengths[i + 1] * 0.032f - timeVal * 9.5f);
                a0 *= wave0;
                a1 *= wave1;
            }

            Color c0 = Color.Lerp(colStart, colEnd, t0);
            c0.a = a0;
            Color c1 = Color.Lerp(colStart, colEnd, t1);
            c1.a = a1;

            Color e0 = c0; e0.a = 0f;
            Color e1 = c1; e1.a = 0f;

            // 4 vertices at a: [outerLeft, coreLeft, coreRight, outerRight]
            int baseIdx = vh.currentVertCount;
            vh.AddVert(a + normal * oW0, e0, Vector2.zero);
            vh.AddVert(a + normal * cW0, c0, Vector2.zero);
            vh.AddVert(a - normal * cW0, c0, Vector2.zero);
            vh.AddVert(a - normal * oW0, e0, Vector2.zero);

            vh.AddVert(b + normal * oW1, e1, Vector2.zero);
            vh.AddVert(b + normal * cW1, c1, Vector2.zero);
            vh.AddVert(b - normal * cW1, c1, Vector2.zero);
            vh.AddVert(b - normal * oW1, e1, Vector2.zero);

            // Outer left AA strip
            AddQuad(vh, baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 4);
            // Core solid strip
            AddQuad(vh, baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 5);
            // Outer right AA strip
            AddQuad(vh, baseIdx + 2, baseIdx + 3, baseIdx + 7, baseIdx + 6);
        }

        // Smooth circular discs at every node/joint + tip so sharp corners and caps never pinch or facet
        const int discSegments = 10;
        for (int i = 0; i < pts.Count; i++)
        {
            float t = lengths[i] / totalLen;
            float taper = 1f - 0.22f * t;
            float rCore = coreHalfWidth * taper;
            float rOuter = outerHalfWidth * taper;
            float alpha = maxAlpha;
            if (shimmer)
                alpha *= 0.55f + 0.45f * Mathf.Sin(lengths[i] * 0.032f - timeVal * 9.5f);

            Color cCenter = Color.Lerp(colStart, colEnd, t);
            cCenter.a = alpha;
            Color cEdge = cCenter;
            cEdge.a = 0f;

            Vector2 center = pts[i];
            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, cCenter, Vector2.zero);

            int ringStart = vh.currentVertCount;
            for (int s = 0; s <= discSegments; s++)
            {
                float ang = (s / (float)discSegments) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                vh.AddVert(center + dir * rCore, cCenter, Vector2.zero);
                vh.AddVert(center + dir * rOuter, cEdge, Vector2.zero);
            }

            for (int s = 0; s < discSegments; s++)
            {
                int i0 = ringStart + s * 2;
                int i1 = ringStart + (s + 1) * 2;
                // Inner core wedge
                vh.AddTriangle(centerIdx, i0, i1);
                // Outer feathered ring quad
                AddQuad(vh, i0, i0 + 1, i1 + 1, i1);
            }
        }
    }

    static void AddQuad(VertexHelper vh, int i0, int i1, int i2, int i3)
    {
        vh.AddTriangle(i0, i1, i2);
        vh.AddTriangle(i0, i2, i3);
    }
}
