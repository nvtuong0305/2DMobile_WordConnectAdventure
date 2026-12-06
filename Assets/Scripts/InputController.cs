using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InputController : MonoBehaviour
{
    public GameObject letterNodePrefab;
    public Transform circleTransform;
    public float radius = 200f;
    public BoardController boardController;

    [Header("Line Drawing Settings")]
    public LineRenderer lineRenderer;
    public Camera mainCamera;
    public Canvas mainCanvas;

    private bool isSelecting = false;
    private bool isShuffling = false;
    private bool interactionEnabled = true;
    private bool feverMode = false;
    private string currentWord = "";
    private readonly List<LetterNode> selectedNodes = new List<LetterNode>();
    private readonly List<LetterNode> spawnedNodes = new List<LetterNode>();
    private readonly List<Vector2> anchorBuffer = new List<Vector2>();

    private TextMeshProUGUI currentWordText;
    private System.Action<string> onCurrentWordChanged;
    private System.Action<SwipeOutcome> onWordOutcome;
    private float baseRadius = -1f;
    private float currentNodeScale = 1f;
    private Coroutine shuffleRoutine;
    private Coroutine tutorialRoutine;
    private GameObject tutorialOverlayObj;
    private SwipeRibbonGraphic swipeRibbon;
    private Color currentLineStart = new Color(1f, 0.72f, 0.16f, 0.96f);
    private Color currentLineEnd = new Color(1f, 0.48f, 0.14f, 0.96f);
    private PlayerProfile.SwipeTrailInfo activeTrail;
    private Vector2 lastMoteLocalPos;
    private bool hasLastMotePos;
    private int selectStartFrame = -1;

    void Awake()
    {
        baseRadius = radius;
        EnsureSwipeRibbon();
    }

    void EnsureSwipeRibbon()
    {
        if (circleTransform == null) return;

        // Disable legacy 3D LineRenderer so only the crisp Canvas-space ribbon renders
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.enabled = false;
        }

        if (swipeRibbon != null) return;
        Transform existing = circleTransform.Find("SwipeRibbonLayer");
        if (existing != null)
        {
            swipeRibbon = existing.GetComponent<SwipeRibbonGraphic>();
        }
        if (swipeRibbon == null)
        {
            GameObject ribbonObj = new GameObject("SwipeRibbonLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(SwipeRibbonGraphic));
            ribbonObj.layer = circleTransform.gameObject.layer;
            ribbonObj.transform.SetParent(circleTransform, false);
            ribbonObj.transform.SetSiblingIndex(0);
            UITheme.Stretch(ribbonObj.GetComponent<RectTransform>());
            swipeRibbon = ribbonObj.GetComponent<SwipeRibbonGraphic>();
        }
        ApplyThemePalette(PlayerProfile.GetEquippedTheme());
    }

    public void ApplyThemePalette(int themeIndex)
    {
        int idx = Mathf.Clamp(themeIndex, 0, PlayerProfile.Themes.Length - 1);
        activeTrail = PlayerProfile.SwipeTrails[PlayerProfile.GetEquippedTrail()];
        if (activeTrail.overrideRibbonColors)
        {
            currentLineStart = activeTrail.startColor;
            currentLineEnd = activeTrail.endColor;
        }
        else
        {
            currentLineStart = PlayerProfile.Themes[idx].lineStart;
            currentLineEnd = PlayerProfile.Themes[idx].lineEnd;
        }
        if (swipeRibbon != null)
            swipeRibbon.SetPalette(currentLineStart, currentLineEnd, feverMode);
    }

    public void RefreshEquippedTrail()
    {
        ApplyThemePalette(PlayerProfile.GetEquippedTheme());
    }

    public void SetFeverMode(bool active)
    {
        feverMode = active;
        if (swipeRibbon != null)
            swipeRibbon.SetPalette(currentLineStart, currentLineEnd, feverMode);
    }

    public void SetupLetters(string letters)
    {
        if (baseRadius <= 0f) baseRadius = radius;
        StopSwipeTutorial();
        EnsureSwipeRibbon();

        isSelecting = false;
        currentWord = "";
        selectedNodes.Clear();
        spawnedNodes.Clear();
        hasLastMotePos = false;
        if (swipeRibbon != null) swipeRibbon.ClearImmediate();
        UpdateCurrentWordDisplay();

        for (int i = circleTransform.childCount - 1; i >= 0; i--)
        {
            Transform child = circleTransform.GetChild(i);
            if (swipeRibbon != null && child == swipeRibbon.transform) continue;
            GameObject oldNode = child.gameObject;
            oldNode.SetActive(false);
            Destroy(oldNode);
        }

        if (string.IsNullOrEmpty(letters)) return;

        int count = letters.Length;
        float effectiveRadius = GetEffectiveRadius(count);
        currentNodeScale = GetNodeScale(count);
        float angleStep = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angle = (90f - (i * angleStep)) * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * effectiveRadius;
            float y = Mathf.Sin(angle) * effectiveRadius;

            GameObject newNode = Instantiate(letterNodePrefab, circleTransform);
            RectTransform nodeRect = newNode.GetComponent<RectTransform>();
            nodeRect.anchoredPosition = new Vector2(x, y);
            nodeRect.localScale = Vector3.one * currentNodeScale;

            Image bg = newNode.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = UITheme.LoadProSprite("letter_node_idle") ?? UITheme.FallbackCircleSprite;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = true;
                bg.color = Color.white;
            }
            UITheme.AddShadow(newNode, new Color(0.24f, 0.14f, 0.05f, 0.34f), new Vector2(0f, -6f));

            char c = char.ToUpper(letters[i]);
            TextMeshProUGUI txt = newNode.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                UITheme.ApplyCleanFont(txt);
                txt.text = c.ToString();
                txt.color = UITheme.WoodDark;
                txt.fontStyle = FontStyles.Bold;
            }
            newNode.name = "Letter_" + c;

            LetterNode nodeScript = newNode.GetComponent<LetterNode>();
            if (nodeScript == null)
                nodeScript = newNode.AddComponent<LetterNode>();

            nodeScript.Setup(c, this, currentNodeScale, i * 0.85f);
            nodeScript.PlayIntroPop(i * 0.032f);
            spawnedNodes.Add(nodeScript);
        }
    }

    float GetEffectiveRadius(int count)
    {
        if (count <= 5) return baseRadius;
        if (count == 6) return baseRadius + 8f;
        if (count == 7) return baseRadius + 16f;
        if (count == 8) return baseRadius + 22f;
        return baseRadius + 26f;
    }

    float GetNodeScale(int count)
    {
        if (count <= 5) return 1f;
        if (count == 6) return 0.94f;
        if (count == 7) return 0.86f;
        if (count == 8) return 0.80f;
        return 0.74f;
    }

    void Update()
    {
        if (!isSelecting) return;

        Vector2 pointerLocal = GetPointerLocalInCircle();

        // Forgiving continuous circular hit-testing so fast swipes never miss letters
        PerformContinuousHitTest(pointerLocal);

        // Update canvas ribbon points + distance-throttled starlight trail motes
        if (swipeRibbon != null && selectedNodes.Count > 0)
        {
            SyncRibbonPoints(pointerLocal);
            float interval = activeTrail.moteIntervalPx > 8f ? activeTrail.moteIntervalPx : 44f;
            if (!hasLastMotePos || (pointerLocal - lastMoteLocalPos).sqrMagnitude >= interval * interval)
            {
                lastMoteLocalPos = pointerLocal;
                hasLastMotePos = true;
                Color moteCol = feverMode
                    ? new Color(1f, 0.76f, 0.28f, 0.88f)
                    : (activeTrail.overrideRibbonColors ? activeTrail.moteColor : Color.Lerp(currentLineStart, Color.white, 0.45f));
                if (!activeTrail.overrideRibbonColors && !feverMode) moteCol.a = 0.78f;
                GameVFX.SpawnTrailMote(this, swipeRibbon.transform, pointerLocal, moteCol, activeTrail.fallingPetals);
            }
        }

        // Fallback release detection anywhere on screen using Unity New Input System
        bool pointerReleased = GameInput.IsPrimaryPointerReleasedThisFrame() ||
            (Time.frameCount > selectStartFrame && !GameInput.IsPrimaryPointerPressed());

        if (pointerReleased)
        {
            FinishSelecting();
        }
    }

    Vector2 GetPointerLocalInCircle()
    {
        RectTransform circleRect = circleTransform as RectTransform;
        if (circleRect == null) return Vector2.zero;

        Vector2 screenPos = GameInput.GetPrimaryPointerPosition();
        Canvas rootCanvas = mainCanvas != null ? mainCanvas.rootCanvas : UITheme.FindRootCanvas(this);
        Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? (rootCanvas.worldCamera != null ? rootCanvas.worldCamera : mainCamera)
            : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(circleRect, screenPos, uiCam, out Vector2 localPt);
        return localPt;
    }

    void PerformContinuousHitTest(Vector2 localPt)
    {
        for (int i = 0; i < spawnedNodes.Count; i++)
        {
            LetterNode node = spawnedNodes[i];
            if (node == null || !node.gameObject.activeInHierarchy) continue;
            RectTransform nr = node.transform as RectTransform;
            if (nr == null) continue;

            float nodeRadius = (nr.sizeDelta.x > 10f ? nr.sizeDelta.x : 120f) * 0.5f * currentNodeScale;
            float captureRadius = nodeRadius * 0.84f;
            if ((localPt - nr.anchoredPosition).sqrMagnitude <= captureRadius * captureRadius)
            {
                HoverSelecting(node);
                break;
            }
        }
    }

    void SyncRibbonPoints(Vector2 pointerLocal)
    {
        if (swipeRibbon == null) return;
        anchorBuffer.Clear();
        for (int i = 0; i < selectedNodes.Count; i++)
        {
            if (selectedNodes[i] == null) continue;
            RectTransform rt = selectedNodes[i].transform as RectTransform;
            if (rt != null) anchorBuffer.Add(rt.anchoredPosition);
        }
        swipeRibbon.SetAnchorsAndPointer(anchorBuffer, pointerLocal);
    }

    public void StartSelecting(LetterNode node)
    {
        if (!interactionEnabled || isShuffling || node == null) return;
        StopSwipeTutorial();
        EnsureSwipeRibbon();

        ResetAllNodeColors();
        isSelecting = true;
        selectStartFrame = Time.frameCount;
        currentWord = "";
        selectedNodes.Clear();
        hasLastMotePos = false;

        RectTransform nr = node.transform as RectTransform;
        Vector2 startAnchor = nr != null ? nr.anchoredPosition : Vector2.zero;
        if (swipeRibbon != null)
            swipeRibbon.BeginDrag(startAnchor, GetPointerLocalInCircle());

        AddNode(node);
    }

    public void HoverSelecting(LetterNode node)
    {
        if (!interactionEnabled || !isSelecting || node == null) return;

        // Backtrack smoothly to second-to-last node when sliding back
        if (selectedNodes.Count >= 2 && node == selectedNodes[selectedNodes.Count - 2])
        {
            RemoveLastNode();
            return;
        }

        if (!selectedNodes.Contains(node))
            AddNode(node);
    }

    public void FinishSelecting()
    {
        if (!isSelecting) return;
        isSelecting = false;

        SwipeOutcome outcome = SwipeOutcome.Cancel;

        if (boardController != null && currentWord.Length > 1)
        {
            List<Image> selectedImages = new List<Image>(selectedNodes.Count);
            List<Vector3> sourcePositions = new List<Vector3>(selectedNodes.Count);
            foreach (var node in selectedNodes)
            {
                if (node == null) continue;
                Image img = node.GetComponent<Image>();
                if (img != null) selectedImages.Add(img);
                sourcePositions.Add(node.transform.position);
            }

            outcome = boardController.CheckAndRevealWord(currentWord, selectedImages, sourcePositions);
        }

        if (swipeRibbon != null)
            swipeRibbon.PlayOutcome(outcome);
        onWordOutcome?.Invoke(outcome);

        ResetAllNodeColors();
        currentWord = "";
        selectedNodes.Clear();
        hasLastMotePos = false;
        UpdateCurrentWordDisplay();
    }

    void ResetAllNodeColors()
    {
        foreach (var node in selectedNodes)
            ResetNodeVisual(node);
    }

    void ResetNodeVisual(LetterNode node)
    {
        if (node == null) return;
        TextMeshProUGUI txt = node.GetComponentInChildren<TextMeshProUGUI>();
        if (txt != null) txt.color = UITheme.WoodDark;
        Image bg = node.GetComponent<Image>();
        if (bg != null)
        {
            Sprite idleSp = UITheme.LoadProSprite("letter_node_idle");
            if (idleSp != null) bg.sprite = idleSp;
            bg.color = Color.white;
        }
        node.SetSelectedVisual(false, currentNodeScale, 0);
    }

    private void AddNode(LetterNode node)
    {
        selectedNodes.Add(node);
        currentWord += node.myLetter;
        UpdateCurrentWordDisplay();

        TextMeshProUGUI txt = node.GetComponentInChildren<TextMeshProUGUI>();
        if (txt != null) txt.color = Color.white;
        Image bg = node.GetComponent<Image>();
        if (bg != null)
        {
            Sprite activeSp = UITheme.LoadProSprite("letter_node_active");
            if (activeSp != null) bg.sprite = activeSp;
            bg.color = Color.white;
        }
        node.SetSelectedVisual(true, currentNodeScale, selectedNodes.Count - 1);

        // Expanding ripple halo + crisp 4-point star sparkles at the wheel node
        RectTransform nr = node.transform as RectTransform;
        if (nr != null && swipeRibbon != null)
        {
            Color fxTint = feverMode ? new Color(1f, 0.72f, 0.24f, 0.92f) : Color.Lerp(currentLineStart, Color.white, 0.35f);
            float baseSz = (nr.sizeDelta.x > 10f ? nr.sizeDelta.x : 120f) * currentNodeScale;
            GameVFX.SpawnRippleRing(this, swipeRibbon.transform, nr.anchoredPosition, fxTint, baseSz * 0.85f, baseSz * 1.55f, 0.28f);
            if (activeTrail.doubleRipple)
                GameVFX.SpawnRippleRing(this, swipeRibbon.transform, nr.anchoredPosition, activeTrail.endColor, baseSz * 1.0f, baseSz * 1.95f, 0.38f);
            GameVFX.SpawnStarSparkles(this, swipeRibbon.transform, nr.anchoredPosition, feverMode ? UITheme.GoldSoft : fxTint, 6, 0.65f);
        }

        if (swipeRibbon != null)
            SyncRibbonPoints(GetPointerLocalInCircle());

        if (SoundManager.instance != null)
            SoundManager.instance.PlaySelectWithPitch(selectedNodes.Count - 1);
        MobileHaptics.LightTick();
    }

    private void RemoveLastNode()
    {
        if (selectedNodes.Count <= 1) return;

        LetterNode lastNode = selectedNodes[selectedNodes.Count - 1];
        selectedNodes.RemoveAt(selectedNodes.Count - 1);
        ResetNodeVisual(lastNode);

        if (currentWord.Length > 0)
            currentWord = currentWord.Substring(0, currentWord.Length - 1);

        UpdateCurrentWordDisplay();
        if (swipeRibbon != null)
            SyncRibbonPoints(GetPointerLocalInCircle());

        if (SoundManager.instance != null)
            SoundManager.instance.PlayBacktrack();
        MobileHaptics.LightTick();
    }

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
        if (!enabled)
        {
            ResetAllNodeColors();
            isSelecting = false;
            currentWord = "";
            selectedNodes.Clear();
            hasLastMotePos = false;
            if (swipeRibbon != null) swipeRibbon.ClearImmediate();
            UpdateCurrentWordDisplay();
        }
    }

    public void SetCurrentWordText(TextMeshProUGUI label, System.Action<string> onChanged = null, System.Action<SwipeOutcome> onOutcome = null)
    {
        currentWordText = label;
        onCurrentWordChanged = onChanged;
        onWordOutcome = onOutcome;
        UpdateCurrentWordDisplay();
    }

    void UpdateCurrentWordDisplay()
    {
        if (currentWordText != null)
            currentWordText.text = string.IsNullOrEmpty(currentWord) ? "KÉO ĐỂ NỐI CHỮ" : currentWord;
        onCurrentWordChanged?.Invoke(currentWord);
    }

    public void ShuffleLetters()
    {
        if (!interactionEnabled || isSelecting || isShuffling || circleTransform == null || spawnedNodes.Count < 2) return;

        List<Vector2> startPositions = new List<Vector2>();
        List<Vector2> targetPositions = new List<Vector2>();
        List<RectTransform> nodes = new List<RectTransform>();
        List<LetterNode> nodeScripts = new List<LetterNode>();

        foreach (LetterNode ln in spawnedNodes)
        {
            if (ln == null || !ln.gameObject.activeSelf) continue;
            RectTransform rect = ln.transform as RectTransform;
            if (rect == null) continue;
            nodes.Add(rect);
            nodeScripts.Add(ln);
            startPositions.Add(rect.anchoredPosition);
            targetPositions.Add(rect.anchoredPosition);
        }

        if (nodes.Count < 2) return;

        for (int i = targetPositions.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            Vector2 temp = targetPositions[i];
            targetPositions[i] = targetPositions[randomIndex];
            targetPositions[randomIndex] = temp;
        }

        if (shuffleRoutine != null) StopCoroutine(shuffleRoutine);
        shuffleRoutine = StartCoroutine(AnimateShuffle(nodes, nodeScripts, startPositions, targetPositions));

        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        if (swipeRibbon != null)
            GameVFX.SpawnStarSparkles(this, swipeRibbon.transform, Vector2.zero, UITheme.GoldSoft, 8, 0.75f);
    }

    IEnumerator AnimateShuffle(List<RectTransform> nodes, List<LetterNode> scripts, List<Vector2> startPos, List<Vector2> endPos)
    {
        isShuffling = true;
        foreach (var s in scripts) if (s != null) s.SetShuffling(true);

        float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float t = Mathf.SmoothStep(0f, 1f, rawT);
            float arcPull = Mathf.Sin(rawT * Mathf.PI);
            float scaleDip = 1f - 0.16f * arcPull;

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null) continue;
                Vector2 linear = Vector2.Lerp(startPos[i], endPos[i], t);
                // Slight inward orbital swirl toward wheel center during shuffle
                Vector2 swirled = Vector2.Lerp(linear, linear * 0.56f, arcPull * 0.65f);
                nodes[i].anchoredPosition = swirled;
                nodes[i].localScale = Vector3.one * (currentNodeScale * scaleDip);
            }

            yield return null;
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] == null) continue;
            nodes[i].anchoredPosition = endPos[i];
            nodes[i].localScale = Vector3.one * currentNodeScale;
        }
        foreach (var s in scripts) if (s != null) s.SetShuffling(false);

        isShuffling = false;
        shuffleRoutine = null;
    }

    public void StartSwipeTutorial(string targetWord)
    {
        StopSwipeTutorial();
        if (string.IsNullOrEmpty(targetWord) || circleTransform == null || !gameObject.activeInHierarchy)
            return;

        string upper = targetWord.Trim().ToUpperInvariant();
        var usedIndices = new HashSet<int>();
        var waypoints = new List<Vector2>(upper.Length);

        for (int cIdx = 0; cIdx < upper.Length; cIdx++)
        {
            char ch = upper[cIdx];
            for (int nIdx = 0; nIdx < spawnedNodes.Count; nIdx++)
            {
                if (usedIndices.Contains(nIdx)) continue;
                LetterNode ln = spawnedNodes[nIdx];
                if (ln != null && char.ToUpperInvariant(ln.myLetter) == ch)
                {
                    RectTransform rt = ln.transform as RectTransform;
                    if (rt != null)
                    {
                        waypoints.Add(rt.anchoredPosition);
                        usedIndices.Add(nIdx);
                        break;
                    }
                }
            }
        }

        if (waypoints.Count < 2) return;
        tutorialRoutine = StartCoroutine(SwipeTutorialRoutine(waypoints));
    }

    public void StopSwipeTutorial()
    {
        if (tutorialRoutine != null)
        {
            StopCoroutine(tutorialRoutine);
            tutorialRoutine = null;
        }
        if (tutorialOverlayObj != null)
        {
            Destroy(tutorialOverlayObj);
            tutorialOverlayObj = null;
        }
    }

    IEnumerator SwipeTutorialRoutine(List<Vector2> waypoints)
    {
        tutorialOverlayObj = new GameObject("SwipeTutorialOverlay", typeof(RectTransform));
        tutorialOverlayObj.layer = circleTransform.gameObject.layer;
        tutorialOverlayObj.transform.SetParent(circleTransform, false);
        tutorialOverlayObj.transform.SetAsLastSibling();
        UITheme.Stretch(tutorialOverlayObj.GetComponent<RectTransform>());

        GameObject glowObj = UITheme.CreateImageObject("TutGlow", tutorialOverlayObj.transform, UITheme.GlowOrbSprite, new Color(1f, 0.86f, 0.34f, 0.72f), false, false);
        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
        glowRect.sizeDelta = new Vector2(96f, 96f);
        Image glowImg = glowObj.GetComponent<Image>();

        Sprite ptrSp = UITheme.LoadProSprite("icon_pointer") ?? UITheme.FallbackCircleSprite;
        GameObject handObj = UITheme.CreateImageObject("TutHand", tutorialOverlayObj.transform, ptrSp, Color.white, false, false);
        RectTransform handRect = handObj.GetComponent<RectTransform>();
        handRect.anchorMin = handRect.anchorMax = new Vector2(0.5f, 0.5f);
        handRect.sizeDelta = new Vector2(74f, 74f);
        handRect.localRotation = Quaternion.Euler(0f, 0f, -18f);
        Image handImg = handObj.GetComponent<Image>();
        handImg.preserveAspect = true;
        UITheme.AddShadow(handObj, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -8f));

        while (tutorialOverlayObj != null)
        {
            tutorialOverlayObj.transform.SetAsLastSibling();
            Vector2 startPt = waypoints[0];
            glowRect.anchoredPosition = startPt;
            handRect.anchoredPosition = startPt + new Vector2(18f, -26f);

            // Fade in & press down on first letter
            float tPress = 0f;
            while (tPress < 0.24f)
            {
                if (tutorialOverlayObj == null) yield break;
                tPress += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(tPress / 0.24f);
                Color hc = Color.white; hc.a = p;
                handImg.color = hc;
                glowImg.color = new Color(1f, 0.86f, 0.34f, 0.72f * p);
                handRect.localScale = Vector3.one * Mathf.Lerp(1.18f, 0.94f, p);
                yield return null;
            }

            if (swipeRibbon != null)
                GameVFX.SpawnRippleRing(this, swipeRibbon.transform, startPt, UITheme.GoldSoft, 90f, 175f, 0.36f);

            // Glide smoothly across each subsequent letter node
            for (int seg = 0; seg < waypoints.Count - 1; seg++)
            {
                Vector2 from = waypoints[seg];
                Vector2 to = waypoints[seg + 1];
                float elapsed = 0f;
                const float segDur = 0.52f;
                while (elapsed < segDur)
                {
                    if (tutorialOverlayObj == null) yield break;
                    elapsed += Time.unscaledDeltaTime;
                    float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / segDur));
                    Vector2 cur = Vector2.Lerp(from, to, s);
                    glowRect.anchoredPosition = cur;
                    handRect.anchoredPosition = cur + new Vector2(18f, -26f);
                    yield return null;
                }
                if (swipeRibbon != null)
                    GameVFX.SpawnRippleRing(this, swipeRibbon.transform, to, UITheme.GoldSoft, 90f, 175f, 0.36f);
            }

            // Lift finger & fade out cleanly
            float tOut = 0f;
            while (tOut < 0.26f)
            {
                if (tutorialOverlayObj == null) yield break;
                tOut += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(tOut / 0.26f);
                Color hc = Color.white; hc.a = 1f - p;
                handImg.color = hc;
                glowImg.color = new Color(1f, 0.86f, 0.34f, 0.72f * (1f - p));
                handRect.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.15f, p);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.42f);
        }
    }
}
