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
    private string currentWord = "";
    private List<LetterNode> selectedNodes = new List<LetterNode>();
    private TextMeshProUGUI currentWordText;
    private System.Action<string> onCurrentWordChanged;
    private float baseRadius = -1f;
    private float currentNodeScale = 1f;
    private Coroutine shuffleRoutine;

    void Awake()
    {
        baseRadius = radius;
        StyleLineRenderer();
    }

    void StyleLineRenderer()
    {
        if (lineRenderer == null) return;
        lineRenderer.numCapVertices = 8;
        lineRenderer.numCornerVertices = 8;
        lineRenderer.startWidth = 0.24f;
        lineRenderer.endWidth = 0.24f;
        ApplyThemePalette(PlayerProfile.GetEquippedTheme());
    }

    public void ApplyThemePalette(int themeIndex)
    {
        if (lineRenderer == null) return;
        int idx = Mathf.Clamp(themeIndex, 0, PlayerProfile.Themes.Length - 1);
        lineRenderer.startColor = PlayerProfile.Themes[idx].lineStart;
        lineRenderer.endColor = PlayerProfile.Themes[idx].lineEnd;
    }

    public void SetupLetters(string letters)
    {
        if (baseRadius <= 0f) baseRadius = radius;
        StyleLineRenderer();

        isSelecting = false;
        currentWord = "";
        selectedNodes.Clear();
        if (lineRenderer != null) lineRenderer.positionCount = 0;
        UpdateCurrentWordDisplay();

        for (int i = circleTransform.childCount - 1; i >= 0; i--)
        {
            GameObject oldNode = circleTransform.GetChild(i).gameObject;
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

            nodeScript.Setup(c, this);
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

        if (lineRenderer != null && mainCamera != null)
        {
            DrawLine();
        }

        // Fallback an toàn: thả tay ở bất kỳ đâu trên màn hình vẫn kết thúc lượt nối chữ.
        bool pointerReleased = Input.GetMouseButtonUp(0) ||
            (Input.touchCount > 0 && (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(0).phase == TouchPhase.Canceled));

        if (pointerReleased)
        {
            FinishSelecting();
        }
    }

    void DrawLine()
    {
        lineRenderer.positionCount = selectedNodes.Count + 1;

        for (int i = 0; i < selectedNodes.Count; i++)
        {
            Vector3 nodePos = selectedNodes[i].transform.position;
            nodePos.z -= 1f;
            lineRenderer.SetPosition(i, nodePos);
        }

        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = mainCanvas != null ? mainCanvas.planeDistance : 100f;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z -= 1f;

        lineRenderer.SetPosition(selectedNodes.Count, mouseWorldPos);
    }

    public void StartSelecting(LetterNode node)
    {
        if (!interactionEnabled || node == null) return;

        ResetAllNodeColors();
        isSelecting = true;
        currentWord = "";
        selectedNodes.Clear();
        AddNode(node);
    }

    public void HoverSelecting(LetterNode node)
    {
        if (!interactionEnabled || !isSelecting || node == null) return;

        // Cho phép vuốt ngược về chữ áp chót để bỏ chọn chữ vừa kéo nhầm.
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

        if (lineRenderer != null) lineRenderer.positionCount = 0;

        if (boardController != null && currentWord.Length > 1)
        {
            List<Image> selectedImages = new List<Image>();
            foreach (var node in selectedNodes)
            {
                if (node == null) continue;
                Image img = node.GetComponent<Image>();
                if (img != null) selectedImages.Add(img);
            }

            boardController.CheckAndRevealWord(currentWord, selectedImages);
        }

        ResetAllNodeColors();
        currentWord = "";
        selectedNodes.Clear();
        UpdateCurrentWordDisplay();
    }

    void ResetAllNodeColors()
    {
        foreach (var node in selectedNodes)
        {
            ResetNodeVisual(node);
        }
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
        node.transform.localScale = Vector3.one * currentNodeScale;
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
        node.transform.localScale = Vector3.one * (currentNodeScale * 1.15f);

        if (SoundManager.instance != null)
            SoundManager.instance.PlaySelectWithPitch(selectedNodes.Count - 1);
        MobileHaptics.LightTick();

        Debug.Log("Từ đang ghép: " + currentWord);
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
            if (lineRenderer != null) lineRenderer.positionCount = 0;
            UpdateCurrentWordDisplay();
        }
    }

    public void SetCurrentWordText(TextMeshProUGUI label, System.Action<string> onChanged = null)
    {
        currentWordText = label;
        onCurrentWordChanged = onChanged;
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
        if (!interactionEnabled || isSelecting || isShuffling || circleTransform == null || circleTransform.childCount < 2) return;

        List<Vector2> startPositions = new List<Vector2>();
        List<Vector2> targetPositions = new List<Vector2>();
        List<RectTransform> nodes = new List<RectTransform>();
        foreach (Transform child in circleTransform)
        {
            if (!child.gameObject.activeSelf) continue;
            RectTransform rect = child as RectTransform;
            if (rect == null) continue;
            nodes.Add(rect);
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
        shuffleRoutine = StartCoroutine(AnimateShuffle(nodes, startPositions, targetPositions));

        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    IEnumerator AnimateShuffle(List<RectTransform> nodes, List<Vector2> startPos, List<Vector2> endPos)
    {
        isShuffling = true;
        float duration = 0.24f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float t = Mathf.SmoothStep(0f, 1f, rawT);
            float scaleDip = 1f - 0.14f * Mathf.Sin(rawT * Mathf.PI);

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null) continue;
                nodes[i].anchoredPosition = Vector2.Lerp(startPos[i], endPos[i], t);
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

        isShuffling = false;
        shuffleRoutine = null;
    }
}
