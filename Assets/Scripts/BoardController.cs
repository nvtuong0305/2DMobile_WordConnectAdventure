using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class BoardController : MonoBehaviour
{
    public InputController inputController;
    public GameManager gameManager;
    public GameObject cellPrefab;
    public Transform boardTransform;
    public float cellSize = 110f;

    private LevelData currentLevelData;
    private HashSet<string> foundWords = new HashSet<string>();

    public void BuildBoard(LevelData data)
    {
        currentLevelData = data;
        foundWords.Clear();

        foreach (Transform child in boardTransform)
            Destroy(child.gameObject);

        foreach (WordData wordData in data.words)
        {
            for (int i = 0; i < wordData.word.Length; i++)
            {
                int x = wordData.startX + (wordData.isVertical ? 0 : i);
                int y = wordData.startY - (wordData.isVertical ? i : 0);
                string cellName = $"Cell_{x}_{y}";

                if (boardTransform.Find(cellName) != null) continue;

                GameObject newCell = Instantiate(cellPrefab, boardTransform);
                RectTransform rect = newCell.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(x * cellSize, y * cellSize);

                TextMeshProUGUI txt = newCell.GetComponentInChildren<TextMeshProUGUI>();
                txt.text = wordData.word[i].ToString().ToUpper();
                txt.gameObject.SetActive(false);

                newCell.name = cellName;
            }
        }

        // Căn giữa lưới sau khi tạo xong
        CenterBoard(data);
    }

    void CenterBoard(LevelData data)
    {
        // Tìm kích thước lưới (min/max x và y)
        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (WordData wd in data.words)
        {
            for (int i = 0; i < wd.word.Length; i++)
            {
                int x = wd.startX + (wd.isVertical ? 0 : i);
                int y = wd.startY - (wd.isVertical ? i : 0);
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }

        // Tính offset để căn giữa quanh (0,0) của boardTransform
        float offsetX = -((minX + maxX) / 2f) * cellSize;
        float offsetY = -((minY + maxY) / 2f) * cellSize;

        foreach (Transform cell in boardTransform)
        {
            RectTransform rect = cell.GetComponent<RectTransform>();
            rect.anchoredPosition += new Vector2(offsetX, offsetY);
        }
    }

    // Cập nhật hàm để nhận thêm danh sách các nút vừa vuốt
    public void CheckAndRevealWord(string submittedWord, List<Image> selectedImages)
    {
        // 1. Trường hợp từ này ĐÃ ĐƯỢC TÌM THẤY RỒI -> Báo sai (hoặc cảnh báo)
        if (foundWords.Contains(submittedWord))
        {
            TriggerWrongEffect(selectedImages);
            if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
            return;
        }

        bool isCorrect = false;
        List<Transform> cellsToReveal = new List<Transform>();

        foreach (WordData wd in currentLevelData.words)
        {
            if (wd.word == submittedWord)
            {
                isCorrect = true;
                foundWords.Add(submittedWord);

                for (int i = 0; i < wd.word.Length; i++)
                {
                    int x = wd.startX + (wd.isVertical ? 0 : i);
                    int y = wd.startY - (wd.isVertical ? i : 0);
                    Transform cell = boardTransform.Find($"Cell_{x}_{y}");
                    if (cell != null) cellsToReveal.Add(cell);
                }

                // Phát hiệu ứng hiện chữ
                StartCoroutine(RevealWithEffect(cellsToReveal));

                // Phát tiếng "Ting" báo đúng
                if (SoundManager.instance != null) SoundManager.instance.PlayCorrect();

                if (gameManager != null)
                    gameManager.OnWordFound(submittedWord);

                break;
            }
        }

        // 2. Trường hợp TỪ KHÔNG CÓ TRONG ĐÁP ÁN -> Báo sai
        if (!isCorrect)
        {
            TriggerWrongEffect(selectedImages);
            if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
        }
    }

    // Hiệu ứng đúng: từng ô hiện ra theo thứ tự + flash xanh lá
    IEnumerator RevealWithEffect(List<Transform> cells)
    {
        foreach (Transform cell in cells)
        {
            Image bg = cell.GetComponent<Image>();
            TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);

            txt.gameObject.SetActive(true);
            bg.color = new Color(0.3f, 0.85f, 0.4f); // xanh lá

            yield return new WaitForSeconds(0.08f);
        }

        // Sau 0.4s, trả về màu trắng
        yield return new WaitForSeconds(0.4f);
        foreach (Transform cell in cells)
        {
            Image bg = cell.GetComponent<Image>();
            if (bg != null) bg.color = Color.white;
        }
    }

    // Hiệu ứng sai: rung ngang các ô đang chọn (truyền vào từ InputController)
    public void TriggerWrongEffect(List<Image> selectedImages)
    {
        StartCoroutine(WrongShake(selectedImages));
    }

    IEnumerator WrongEffect()
    {
        // Fallback nếu không có selectedImages
        yield return null;
    }

    IEnumerator WrongShake(List<Image> images)
    {
        // 1. Lưu lại vị trí ban đầu của từng nút chữ
        List<Vector2> originalPositions = new List<Vector2>();
        foreach (var img in images)
        {
            if (img != null)
                originalPositions.Add(img.GetComponent<RectTransform>().anchoredPosition);
            else
                originalPositions.Add(Vector2.zero);
        }

        // 2. Flash màu đỏ
        foreach (var img in images)
            if (img != null) img.color = new Color(0.95f, 0.3f, 0.3f);

        // 3. Rung ngang
        float duration = 0.05f;
        float offset = 12f;
        for (int i = 0; i < 6; i++)
        {
            float dir = (i % 2 == 0) ? offset : -offset;
            foreach (var img in images)
            {
                if (img != null)
                {
                    RectTransform rt = img.GetComponent<RectTransform>();
                    rt.anchoredPosition += new Vector2(dir, 0);
                }
            }
            yield return new WaitForSeconds(duration);
        }

        // 4. Trả về màu trắng và trả về VỊ TRÍ GỐC đã lưu
        for (int i = 0; i < images.Count; i++)
        {
            if (images[i] != null)
            {
                images[i].color = Color.white;
                images[i].GetComponent<RectTransform>().anchoredPosition = originalPositions[i];
            }
        }
    }

    void Start()
    {
        if (gameManager != null) return;

        LevelData testLevel = new LevelData
        {
            levelLetters = "ANI",
            words = new List<WordData>
            {
                new WordData { word = "AN",  startX = 0, startY = 0, isVertical = false },
                new WordData { word = "AIN", startX = 0, startY = 0, isVertical = true }
            }
        };

        BuildBoard(testLevel);
        if (inputController != null)
            inputController.SetupLetters(testLevel.levelLetters);
    }

    public void UseHint()
    {
        // 1. Kiểm tra xem người chơi có đủ 25 vàng không (gọi hàm từ GameManager)
        if (gameManager != null && gameManager.SpendCoins(25))
        {
            // 2. Gom tất cả các ô chữ ĐANG BỊ ẨN vào một danh sách
            List<Transform> hiddenCells = new List<Transform>();
            foreach (Transform cell in boardTransform)
            {
                TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null && !txt.gameObject.activeSelf)
                {
                    hiddenCells.Add(cell);
                }
            }

            // 3. Nếu còn ô ẩn, chọn ngẫu nhiên 1 ô và lật nó lên
            if (hiddenCells.Count > 0)
            {
                int randomIndex = Random.Range(0, hiddenCells.Count);
                Transform chosenCell = hiddenCells[randomIndex];

                TextMeshProUGUI txt = chosenCell.GetComponentInChildren<TextMeshProUGUI>(true);
                txt.gameObject.SetActive(true);

                // Đổi màu nền ô chữ một chút để người chơi chú ý
                chosenCell.GetComponent<Image>().color = new Color(0.9f, 0.9f, 0.5f);

                // Phát âm thanh
                if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            }
        }
        else
        {
            Debug.Log("Không đủ tiền mua gợi ý!");
        }
    }
}