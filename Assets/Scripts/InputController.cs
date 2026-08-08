using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class InputController : MonoBehaviour
{
    public GameObject letterNodePrefab;
    public Transform circleTransform;
    public float radius = 200f;
    public BoardController boardController;

    // --- CÁC BIẾN MỚI CHO VẼ ĐƯỜNG KẺ ---
    [Header("Line Drawing Settings")]
    public LineRenderer lineRenderer;
    public Camera mainCamera;
    public Canvas mainCanvas;
    // ------------------------------------

    private bool isSelecting = false;
    private string currentWord = "";
    private List<LetterNode> selectedNodes = new List<LetterNode>();

    public void SetupLetters(string letters)
    {
        isSelecting = false;
        currentWord = "";
        selectedNodes.Clear();
        if (lineRenderer != null) lineRenderer.positionCount = 0; // Xóa đường kẻ cũ

        for (int i = circleTransform.childCount - 1; i >= 0; i--)
            DestroyImmediate(circleTransform.GetChild(i).gameObject);

        int count = letters.Length;
        float angleStep = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angle = (90f - (i * angleStep)) * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;

            GameObject newNode = Instantiate(letterNodePrefab, circleTransform);
            newNode.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, y);

            char c = letters[i];
            newNode.GetComponentInChildren<TextMeshProUGUI>().text = c.ToString().ToUpper();
            newNode.name = "Letter_" + c;

            LetterNode nodeScript = newNode.GetComponent<LetterNode>();
            if (nodeScript == null)
                nodeScript = newNode.AddComponent<LetterNode>();

            nodeScript.Setup(c, this);
        }
    }

    // --- HÀM MỚI: LIÊN TỤC VẼ ĐƯỜNG KHI ĐANG VUỐT ---
    void Update()
    {
        if (isSelecting && lineRenderer != null && mainCamera != null)
        {
            DrawLine();
        }
    }

    void DrawLine()
    {
        // 1. Số lượng điểm = Số chữ cái đã chọn + 1 (điểm của con trỏ chuột/tay)
        lineRenderer.positionCount = selectedNodes.Count + 1;

        // 2. Chốt các điểm đi qua tâm các chữ cái
        for (int i = 0; i < selectedNodes.Count; i++)
        {
            Vector3 nodePos = selectedNodes[i].transform.position;
            nodePos.z -= 1f; // Đẩy nổ lên trên UI để không bị che
            lineRenderer.SetPosition(i, nodePos);
        }

        // 3. Cập nhật điểm cuối cùng theo ngón tay/chuột
        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = mainCanvas != null ? mainCanvas.planeDistance : 100f;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z -= 1f;

        lineRenderer.SetPosition(selectedNodes.Count, mouseWorldPos);
    }
    // -------------------------------------------------

    public void StartSelecting(LetterNode node)
    {
        ResetAllNodeColors();
        isSelecting = true;
        currentWord = "";
        selectedNodes.Clear();
        AddNode(node);
    }

    public void HoverSelecting(LetterNode node)
    {
        if (isSelecting && !selectedNodes.Contains(node))
            AddNode(node);
    }

    public void FinishSelecting()
    {
        if (!isSelecting) return;
        isSelecting = false;

        // Xóa đường kẻ khi nhả tay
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

            // Gửi cả "từ khóa" và "các nút chữ cái" sang cho BoardController tự phán xử
            boardController.CheckAndRevealWord(currentWord, selectedImages);
        }

        ResetAllNodeColors();
        currentWord = "";
        selectedNodes.Clear();
    }

    void ResetAllNodeColors()
    {
        foreach (var node in selectedNodes)
        {
            if (node == null) continue;
            TextMeshProUGUI txt = node.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.color = Color.black;
        }
    }

    int GetRevealedCellCount()
    {
        int count = 0;
        foreach (Transform cell in boardController.boardTransform)
        {
            TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null && txt.gameObject.activeSelf) count++;
        }
        return count;
    }

    private void AddNode(LetterNode node)
    {
        selectedNodes.Add(node);
        currentWord += node.myLetter;

        TextMeshProUGUI txt = node.GetComponentInChildren<TextMeshProUGUI>();
        if (txt != null) txt.color = new Color(0.9f, 0.6f, 0f); // Đổi màu vàng khi chọn

        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        Debug.Log("Từ đang ghép: " + currentWord);
    }
}