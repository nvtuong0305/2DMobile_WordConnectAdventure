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
    private readonly HashSet<Vector2Int> revealedHintCoords = new HashSet<Vector2Int>();
    private Dictionary<Vector2Int, Transform> cellMap = new Dictionary<Vector2Int, Transform>();
    private HashSet<Vector2Int> goldenCoords = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> awardedGoldenCoords = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> frostCoords = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> awardedFrostCoords = new HashSet<Vector2Int>();
    private readonly HashSet<string> cluedWords = new HashSet<string>();
    private bool freeMeaningClueUsedThisLevel;
    private Coroutine wrongShakeRoutine;
    private Coroutine clueGlowRoutine;
    private List<Transform> activeClueCells;
    private List<Image> activeShakeImages;
    private List<Vector2> activeShakeOriginalPositions;
    private bool isTargetingHint;
    private Coroutine targetPulseRoutine;

    public bool IsTargetingHint => isTargetingHint;
    public bool HasFreeMeaningClue => !freeMeaningClueUsedThisLevel;

    public void BuildBoard(LevelData data)
    {
        StopAllCoroutines();
        RestoreActiveShake();
        RestoreActiveClueCells();
        isTargetingHint = false;
        targetPulseRoutine = null;
        clueGlowRoutine = null;
        freeMeaningClueUsedThisLevel = false;
        cluedWords.Clear();

        currentLevelData = data;
        foundWords.Clear();
        cellMap.Clear();
        revealedHintCoords.Clear();
        goldenCoords.Clear();
        awardedGoldenCoords.Clear();
        frostCoords.Clear();
        awardedFrostCoords.Clear();

        if (data == null || data.words == null || data.words.Count == 0)
            return;

        // Tính khung bao 1 lần duy nhất cho cả thu phóng ô và căn giữa bảng.
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (WordData word in data.words)
        {
            for (int i = 0; i < word.word.Length; i++)
            {
                int px = word.startX + (word.isVertical ? 0 : i);
                int py = word.startY - (word.isVertical ? i : 0);
                minX = Mathf.Min(minX, px);
                maxX = Mathf.Max(maxX, px);
                minY = Mathf.Min(minY, py);
                maxY = Mathf.Max(maxY, py);
            }
        }

        int boardColumns = Mathf.Max(1, maxX - minX + 1);
        int boardRows = Mathf.Max(1, maxY - minY + 1);

        RectTransform boardRect = boardTransform as RectTransform;
        float availableWidth = (boardRect != null && boardRect.sizeDelta.x > 100f) ? boardRect.sizeDelta.x - 48f : 780f;
        float availableHeight = (boardRect != null && boardRect.sizeDelta.y > 100f) ? boardRect.sizeDelta.y - 48f : 610f;
        cellSize = Mathf.Min(110f, availableWidth / boardColumns, availableHeight / boardRows);

        for (int i = boardTransform.childCount - 1; i >= 0; i--)
        {
            GameObject oldCell = boardTransform.GetChild(i).gameObject;
            oldCell.SetActive(false);
            Destroy(oldCell);
        }

        float offsetX = -((minX + maxX) / 2f) * cellSize;
        float offsetY = -((minY + maxY) / 2f) * cellSize;

        foreach (WordData wordData in data.words)
        {
            for (int i = 0; i < wordData.word.Length; i++)
            {
                int x = wordData.startX + (wordData.isVertical ? 0 : i);
                int y = wordData.startY - (wordData.isVertical ? i : 0);
                Vector2Int coord = new Vector2Int(x, y);

                if (cellMap.ContainsKey(coord)) continue;

                GameObject newCell = Instantiate(cellPrefab, boardTransform);
                RectTransform rect = newCell.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(x * cellSize + offsetX, y * cellSize + offsetY);
                rect.sizeDelta = Vector2.one * (cellSize * 0.88f);

                Image cellBg = newCell.GetComponent<Image>();
                if (cellBg != null)
                {
                    Sprite hiddenSp = UITheme.LoadProSprite("tile_hidden") ?? UITheme.FallbackRoundedSprite;
                    cellBg.sprite = hiddenSp;
                    cellBg.type = Image.Type.Sliced;
                    cellBg.color = Color.white;
                    cellBg.raycastTarget = false;
                }
                UITheme.AddShadow(newCell, new Color(0.02f, 0.06f, 0.12f, 0.38f), new Vector2(0f, -5f));

                TextMeshProUGUI txt = newCell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null)
                {
                    UITheme.ApplyCleanFont(txt);
                    txt.text = wordData.word[i].ToString().ToUpper();
                    txt.fontSize = Mathf.Min(cellSize * 0.55f, 58f);
                    txt.color = UITheme.WoodDark;
                    txt.fontStyle = FontStyles.Bold;
                    txt.raycastTarget = false;
                    txt.gameObject.SetActive(false);
                }

                newCell.name = $"Cell_{x}_{y}";
                cellMap[coord] = newCell.transform;

                Button cellBtn = newCell.GetComponent<Button>();
                if (cellBtn == null) cellBtn = newCell.AddComponent<Button>();
                cellBtn.transition = Selectable.Transition.None;
                Vector2Int capturedCoord = coord;
                cellBtn.onClick.RemoveAllListeners();
                cellBtn.onClick.AddListener(() => OnCellClicked(capturedCoord));
                cellBtn.interactable = false;
            }
        }

        // Golden Bonus Tiles mode: highlight 3 distinct cells across the board
        if (data.mode == "golden" && cellMap.Count > 0)
        {
            MarkSpecialModeCells(goldenCoords, "tile_golden");
        }
        else if (data.mode == "frost" && cellMap.Count > 0)
        {
            MarkSpecialModeCells(frostCoords, "tile_frost");
        }

        if (gameObject.activeInHierarchy && cellMap.Count > 0)
        {
            List<Transform> orderedCells = new List<Transform>(cellMap.Values);
            StartCoroutine(PlayBoardEntranceWave(orderedCells));
        }
    }

    IEnumerator PlayBoardEntranceWave(List<Transform> cells)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i] != null) cells[i].localScale = Vector3.zero;
        }
        yield return null;

        for (int i = 0; i < cells.Count; i++)
        {
            if (cells[i] != null) StartCoroutine(PopInCell(cells[i], flipVertical: false));
            yield return new WaitForSeconds(0.012f);
        }
    }

    void MarkSpecialModeCells(HashSet<Vector2Int> targetSet, string spriteName)
    {
        List<Vector2Int> coords = new List<Vector2Int>(cellMap.Keys);
        int targetCount = Mathf.Min(3, Mathf.Max(1, coords.Count / 4));
        int step = Mathf.Max(1, coords.Count / targetCount);
        Sprite sp = UITheme.LoadProSprite(spriteName);
        for (int k = 0; k < coords.Count && targetSet.Count < targetCount; k += step)
        {
            Vector2Int gc = coords[k];
            targetSet.Add(gc);
            if (sp != null && cellMap.TryGetValue(gc, out Transform cellTf))
            {
                Image bg = cellTf.GetComponent<Image>();
                if (bg != null)
                {
                    bg.sprite = sp;
                    bg.color = Color.white;
                }
            }
        }
    }

    public SwipeOutcome CheckAndRevealWord(string submittedWord, List<Image> selectedImages, List<Vector3> sourceNodeWorldPositions = null)
    {
        if (currentLevelData == null || currentLevelData.words == null || string.IsNullOrWhiteSpace(submittedWord))
            return SwipeOutcome.Cancel;

        string normalized = submittedWord.ToUpperInvariant();

        if (foundWords.Contains(normalized))
        {
            List<Transform> existingCells = GetWordCells(normalized);
            if (existingCells.Count > 0)
                StartCoroutine(HighlightExistingWord(existingCells));

            if (gameManager != null)
                gameManager.ShowToast("Bạn đã tìm từ này rồi!", new Color(0.45f, 0.85f, 1f));

            if (SoundManager.instance != null)
                SoundManager.instance.PlaySelect();

            return SwipeOutcome.Duplicate;
        }

        foreach (WordData wd in currentLevelData.words)
        {
            if (wd.word.ToUpper() == normalized)
            {
                CompleteWord(wd, playCorrectSound: true, sourceNodeWorldPositions: sourceNodeWorldPositions);
                return SwipeOutcome.Correct;
            }
        }

        // TÍCH HỢP TỪ VỰNG ẨN: Kiểm tra nếu từ này không có trên bảng đáp án
        bool isBonusWord = false;
        if (gameManager != null)
            isBonusWord = gameManager.CheckBonusWord(normalized);

        if (isBonusWord)
        {
            if (sourceNodeWorldPositions != null && sourceNodeWorldPositions.Count > 0 && gameManager != null)
            {
                RectTransform jarRect = gameManager.GetBonusJarRect();
                if (jarRect != null)
                    GameVFX.SpawnBonusJarArc(gameManager, sourceNodeWorldPositions[sourceNodeWorldPositions.Count / 2], jarRect, 5);
            }
            return SwipeOutcome.Bonus;
        }

        if (gameManager != null)
            gameManager.OnWrongAttempt();

        TriggerWrongEffect(selectedImages);

        if (SoundManager.instance != null)
            SoundManager.instance.PlayWrong();

        return SwipeOutcome.Wrong;
    }

    public int RestoreFoundWords(IEnumerable<string> savedWords)
    {
        if (currentLevelData == null || currentLevelData.words == null || savedWords == null) return 0;

        HashSet<string> savedSet = new HashSet<string>();
        foreach (string w in savedWords)
        {
            if (!string.IsNullOrWhiteSpace(w))
                savedSet.Add(w.Trim().ToUpper());
        }

        Sprite revealedSp = UITheme.LoadProSprite("tile_revealed");
        int restoredCount = 0;

        foreach (WordData wd in currentLevelData.words)
        {
            string key = wd.word.ToUpper();
            if (!savedSet.Contains(key) || foundWords.Contains(key)) continue;

            foundWords.Add(key);
            restoredCount++;

            List<Transform> cells = GetWordCells(wd);
            foreach (Transform cell in cells)
            {
                if (cell == null) continue;
                TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null) txt.gameObject.SetActive(true);
                Image bg = cell.GetComponent<Image>();
                if (bg != null)
                {
                    if (revealedSp != null) bg.sprite = revealedSp;
                    bg.color = Color.white;
                    bg.raycastTarget = true;
                }
                Button cellBtn = cell.GetComponent<Button>();
                if (cellBtn != null) cellBtn.interactable = true;
            }
            for (int i = 0; i < wd.word.Length; i++)
            {
                int x = wd.startX + (wd.isVertical ? 0 : i);
                int y = wd.startY - (wd.isVertical ? i : 0);
                Vector2Int c = new Vector2Int(x, y);
                awardedGoldenCoords.Add(c);
                awardedFrostCoords.Add(c);
            }
        }

        return restoredCount;
    }

    void CompleteWord(WordData wd, bool playCorrectSound, List<Vector3> sourceNodeWorldPositions = null)
    {
        string key = wd.word.ToUpper();
        if (foundWords.Contains(key)) return;

        foundWords.Add(key);
        RestoreActiveClueCells();

        int goldenBonusCount = 0;
        int frostShatterCount = 0;
        for (int i = 0; i < wd.word.Length; i++)
        {
            int x = wd.startX + (wd.isVertical ? 0 : i);
            int y = wd.startY - (wd.isVertical ? i : 0);
            Vector2Int c = new Vector2Int(x, y);
            if (goldenCoords.Contains(c) && !awardedGoldenCoords.Contains(c))
            {
                awardedGoldenCoords.Add(c);
                goldenBonusCount++;
            }
            if (frostCoords.Contains(c) && !awardedFrostCoords.Contains(c))
            {
                awardedFrostCoords.Add(c);
                frostShatterCount++;
                if (cellMap.TryGetValue(c, out Transform frostTf) && frostTf != null && gameManager != null)
                {
                    GameVFX.SpawnSparklesWorld(gameManager, frostTf.position, new Color(0.52f, 0.90f, 1f), 10);
                    GameVFX.SpawnFloatingTextWorld(gameManager, frostTf.position, "+10 BĂNG!", new Color(0.58f, 0.94f, 1f));
                }
            }
        }

        List<Transform> cellsToReveal = GetWordCells(wd);
        if (sourceNodeWorldPositions != null && sourceNodeWorldPositions.Count == cellsToReveal.Count && cellsToReveal.Count > 0 && gameObject.activeInHierarchy)
        {
            StartCoroutine(RevealWithFlyingArcs(wd, cellsToReveal, sourceNodeWorldPositions, goldenBonusCount > 0));
        }
        else
        {
            StartCoroutine(RevealWithEffect(cellsToReveal));
        }

        if (cellsToReveal.Count > 0 && gameManager != null)
        {
            Transform midCell = cellsToReveal[cellsToReveal.Count / 2];
            if (midCell != null)
            {
                Color fxCol = goldenBonusCount > 0 ? UITheme.GoldSoft : new Color(0.45f, 0.95f, 0.65f);
                GameVFX.SpawnSparklesWorld(gameManager, midCell.position, fxCol, 10);
                GameVFX.SpawnRippleRingWorld(gameManager, midCell.position, fxCol, 90f, 240f, 0.34f);
            }
        }
        if (boardTransform != null && gameObject.activeInHierarchy)
            StartCoroutine(PunchScale(boardTransform, 1.022f, 0.20f));

        if (playCorrectSound)
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayCorrect();
            MobileHaptics.SuccessPulse();
        }

        if (gameManager != null)
        {
            if (goldenBonusCount > 0)
            {
                if (SoundManager.instance != null) SoundManager.instance.PlayGoldenChime();
                gameManager.OnGoldenTilesCollected(goldenBonusCount * 10);
            }
            if (frostShatterCount > 0)
            {
                if (SoundManager.instance != null) SoundManager.instance.PlayFrostBreak();
                gameManager.OnFrostTilesShattered(frostShatterCount * 10);
            }
            gameManager.OnWordFound(key, wd.meaning);
        }
    }

    IEnumerator RevealWithFlyingArcs(WordData wd, List<Transform> cells, List<Vector3> sourceWorldPos, bool isGolden)
    {
        Sprite correctSp = UITheme.LoadProSprite("tile_correct");
        Sprite revealedSp = UITheme.LoadProSprite("tile_revealed");
        MonoBehaviour fxHost = gameManager != null ? (MonoBehaviour)gameManager : this;

        for (int i = 0; i < cells.Count; i++)
        {
            Transform cell = cells[i];
            if (cell == null) continue;
            char ch = i < wd.word.Length ? wd.word[i] : ' ';
            Vector3 srcPos = i < sourceWorldPos.Count ? sourceWorldPos[i] : cell.position;

            Transform capturedCell = cell;
            GameVFX.SpawnFlyingLetterArc(fxHost, srcPos, capturedCell.position, ch, i * 0.036f, () =>
            {
                if (capturedCell == null) return;
                TextMeshProUGUI txt = capturedCell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null) txt.gameObject.SetActive(true);
                Image bg = capturedCell.GetComponent<Image>();
                if (bg != null)
                {
                    if (correctSp != null) bg.sprite = correctSp;
                    bg.color = Color.white;
                }
                if (gameObject.activeInHierarchy)
                    StartCoroutine(PopInCell(capturedCell, flipVertical: true));
                GameVFX.SpawnStarSparkles(fxHost, capturedCell.parent, (capturedCell as RectTransform).anchoredPosition,
                    isGolden ? UITheme.GoldSoft : new Color(0.55f, 0.96f, 0.70f), 6, 0.55f);
            });
        }

        yield return new WaitForSecondsRealtime(cells.Count * 0.036f + 0.52f);

        foreach (Transform cell in cells)
        {
            if (cell == null) continue;
            Image bg = cell.GetComponent<Image>();
            if (bg != null)
            {
                if (revealedSp != null) bg.sprite = revealedSp;
                bg.color = Color.white;
                bg.raycastTarget = true;
            }
            Button cellBtn = cell.GetComponent<Button>();
            if (cellBtn != null) cellBtn.interactable = true;
        }
    }

    List<Transform> GetWordCells(string word)
    {
        foreach (WordData wd in currentLevelData.words)
        {
            if (wd.word.ToUpper() == word)
                return GetWordCells(wd);
        }
        return new List<Transform>();
    }

    List<Transform> GetWordCells(WordData wd)
    {
        List<Transform> cells = new List<Transform>(wd.word.Length);
        for (int i = 0; i < wd.word.Length; i++)
        {
            int x = wd.startX + (wd.isVertical ? 0 : i);
            int y = wd.startY - (wd.isVertical ? i : 0);
            if (cellMap.TryGetValue(new Vector2Int(x, y), out Transform cell) && cell != null)
                cells.Add(cell);
        }
        return cells;
    }

    IEnumerator HighlightExistingWord(List<Transform> cells)
    {
        foreach (Transform cell in cells)
        {
            if (cell == null) continue;
            Image bg = cell.GetComponent<Image>();
            if (bg != null) bg.color = UITheme.TileDuplicate;
            StartCoroutine(PunchScale(cell, 1.12f, 0.22f));
        }

        yield return new WaitForSeconds(0.28f);

        foreach (Transform cell in cells)
        {
            if (cell == null) continue;
            Image bg = cell.GetComponent<Image>();
            if (bg != null) bg.color = Color.white;
        }
    }

    IEnumerator RevealWithEffect(List<Transform> cells)
    {
        Sprite correctSp = UITheme.LoadProSprite("tile_correct");
        Sprite revealedSp = UITheme.LoadProSprite("tile_revealed");

        foreach (Transform cell in cells)
        {
            if (cell == null) continue;
            Image bg = cell.GetComponent<Image>();
            TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);

            if (txt != null) txt.gameObject.SetActive(true);
            if (bg != null)
            {
                if (correctSp != null) bg.sprite = correctSp;
                bg.color = Color.white;
            }
            StartCoroutine(PopInCell(cell));

            yield return new WaitForSeconds(0.065f);
        }

        yield return new WaitForSeconds(0.35f);

        foreach (Transform cell in cells)
        {
            if (cell == null) continue;
            Image bg = cell.GetComponent<Image>();
            if (bg != null)
            {
                if (revealedSp != null) bg.sprite = revealedSp;
                bg.color = Color.white;
                bg.raycastTarget = true;
            }
            Button cellBtn = cell.GetComponent<Button>();
            if (cellBtn != null) cellBtn.interactable = true;
        }
    }

    IEnumerator PopInCell(Transform cell, bool flipVertical = false)
    {
        if (cell == null) yield break;
        float upDuration = 0.11f;
        float downDuration = 0.12f;
        float elapsed = 0f;

        while (elapsed < upDuration)
        {
            if (cell == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / upDuration));
            float sx = Mathf.Lerp(0.72f, 1.18f, t);
            float sy = flipVertical ? Mathf.Lerp(0.32f, 1.22f, t) : sx;
            cell.localScale = new Vector3(sx, sy, 1f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < downDuration)
        {
            if (cell == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / downDuration));
            float sx = Mathf.Lerp(1.18f, 1f, t);
            float sy = flipVertical ? Mathf.Lerp(1.22f, 1f, t) : sx;
            cell.localScale = new Vector3(sx, sy, 1f);
            yield return null;
        }

        if (cell != null) cell.localScale = Vector3.one;
    }

    IEnumerator PunchScale(Transform target, float peakScale, float totalDuration)
    {
        if (target == null) yield break;
        float half = totalDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            target.localScale = Vector3.one * Mathf.Lerp(1f, peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            target.localScale = Vector3.one * Mathf.Lerp(peakScale, 1f, t);
            yield return null;
        }

        if (target != null) target.localScale = Vector3.one;
    }

    public void TriggerWrongEffect(List<Image> selectedImages)
    {
        MobileHaptics.ErrorBuzz();
        if (wrongShakeRoutine != null)
        {
            StopCoroutine(wrongShakeRoutine);
            RestoreActiveShake();
        }
        if (selectedImages != null && selectedImages.Count > 0)
            wrongShakeRoutine = StartCoroutine(WrongShake(selectedImages));
    }

    void RestoreActiveShake()
    {
        if (activeShakeImages != null && activeShakeOriginalPositions != null)
        {
            int count = Mathf.Min(activeShakeImages.Count, activeShakeOriginalPositions.Count);
            for (int i = 0; i < count; i++)
            {
                if (activeShakeImages[i] != null)
                {
                    activeShakeImages[i].color = Color.white;
                    activeShakeImages[i].GetComponent<RectTransform>().anchoredPosition = activeShakeOriginalPositions[i];
                }
            }
        }
        activeShakeImages = null;
        activeShakeOriginalPositions = null;
        wrongShakeRoutine = null;
    }

    IEnumerator WrongShake(List<Image> images)
    {
        activeShakeImages = new List<Image>(images);
        activeShakeOriginalPositions = new List<Vector2>(images.Count);

        foreach (var img in activeShakeImages)
        {
            if (img != null)
                activeShakeOriginalPositions.Add(img.GetComponent<RectTransform>().anchoredPosition);
            else
                activeShakeOriginalPositions.Add(Vector2.zero);
        }

        foreach (var img in activeShakeImages)
        {
            if (img != null)
                img.color = new Color(0.95f, 0.3f, 0.3f);
        }

        float duration = 0.05f;
        float offset = 12f;

        for (int i = 0; i < 6; i++)
        {
            float dir = (i % 2 == 0) ? offset : -offset;

            for (int j = 0; j < activeShakeImages.Count; j++)
            {
                if (activeShakeImages[j] != null)
                {
                    RectTransform rt = activeShakeImages[j].GetComponent<RectTransform>();
                    rt.anchoredPosition = activeShakeOriginalPositions[j] + new Vector2(dir, 0f);
                }
            }

            yield return new WaitForSeconds(duration);
        }

        RestoreActiveShake();
    }

    void Start()
    {
        if (gameManager != null) return;

        LevelData testLevel = new LevelData
        {
            levelLetters = "ANI",
            words = new List<WordData>
            {
                new WordData { word = "AN", startX = 0, startY = 0, isVertical = false },
                new WordData { word = "AIN", startX = 0, startY = 0, isVertical = true }
            }
        };

        BuildBoard(testLevel);

        if (inputController != null)
            inputController.SetupLetters(testLevel.levelLetters);
    }

    public void UseHint()
    {
        if (gameManager == null || !gameManager.CanInteract) return;
        CancelTargetHintMode();

        List<Transform> hiddenCells = GetHiddenCells();
        if (hiddenCells.Count == 0)
        {
            gameManager.ShowToast("Tất cả ô đã được mở!", new Color(0.3f, 0.85f, 0.95f));
            return;
        }

        if (!gameManager.SpendCoins(25, deferSave: true))
        {
            gameManager.PromptCoinRefill(25);
            return;
        }

        Transform chosenCell = hiddenCells[Random.Range(0, hiddenCells.Count)];
        foreach (var entry in cellMap)
        {
            if (entry.Value != chosenCell) continue;
            revealedHintCoords.Add(entry.Key);
            break;
        }
        RevealSingleHintCell(chosenCell);
        gameManager.OnHintUsed();
        gameManager.ShowToast("Gợi ý -25 vàng", new Color(1f, 0.78f, 0.2f));
        if (SoundManager.instance != null) SoundManager.instance.PlayHint();

        CheckWordsCompletedByHint();
        gameManager.SaveHintProgress();
    }

    public void UseRocketRevealWord()
    {
        if (gameManager == null || !gameManager.CanInteract || currentLevelData == null || currentLevelData.words == null) return;
        CancelTargetHintMode();

        WordData target = null;
        foreach (WordData wd in currentLevelData.words)
        {
            if (wd == null) continue;
            if (foundWords.Contains(wd.word.ToUpper())) continue;
            if (target == null || wd.word.Length < target.word.Length)
                target = wd;
        }

        if (target == null)
        {
            gameManager.ShowToast("Tất cả từ đã được giải!", new Color(0.3f, 0.85f, 0.95f));
            return;
        }

        if (!gameManager.SpendCoins(60, deferSave: true))
        {
            gameManager.PromptCoinRefill(60);
            return;
        }

        gameManager.OnHintUsed();
        gameManager.ShowToast($"Tên Lửa mở từ: {target.word} (-60 vàng)", UITheme.GoldSoft);
        if (SoundManager.instance != null) SoundManager.instance.PlayRocket();
        CompleteWord(target, playCorrectSound: true);
        gameManager.SaveHintProgress();
    }

    public void ToggleTargetHintMode()
    {
        if (gameManager == null || !gameManager.CanInteract) return;

        if (isTargetingHint)
        {
            CancelTargetHintMode();
            gameManager.ShowToast("Đã hủy chọn ô gợi ý", UITheme.GoldSoft);
            return;
        }

        List<Transform> hiddenCells = GetHiddenCells();
        if (hiddenCells.Count == 0)
        {
            gameManager.ShowToast("Tất cả ô đã được mở!", new Color(0.3f, 0.85f, 0.95f));
            return;
        }

        if (gameManager.CurrentCoins < 35)
        {
            gameManager.PromptCoinRefill(35);
            return;
        }

        isTargetingHint = true;
        Sprite selSp = UITheme.LoadProSprite("tile_selectable");
        foreach (Transform cell in hiddenCells)
        {
            Image bg = cell.GetComponent<Image>();
            if (bg != null)
            {
                if (selSp != null) bg.sprite = selSp;
                bg.raycastTarget = true;
            }
            Button btn = cell.GetComponent<Button>();
            if (btn != null) btn.interactable = true;
        }

        if (targetPulseRoutine != null) StopCoroutine(targetPulseRoutine);
        targetPulseRoutine = StartCoroutine(PulseSelectableCells(hiddenCells));
        gameManager.ShowToast("Chạm vào 1 ô trống để mở chữ (-35 vàng)", UITheme.TileDuplicate);
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
    }

    public void CancelTargetHintMode()
    {
        if (!isTargetingHint) return;
        isTargetingHint = false;
        if (targetPulseRoutine != null)
        {
            StopCoroutine(targetPulseRoutine);
            targetPulseRoutine = null;
        }

        Sprite hiddenSp = UITheme.LoadProSprite("tile_hidden") ?? UITheme.FallbackRoundedSprite;
        Sprite goldenSp = UITheme.LoadProSprite("tile_golden");
        Sprite frostSp = UITheme.LoadProSprite("tile_frost");
        foreach (var kv in cellMap)
        {
            Transform cell = kv.Value;
            if (cell == null) continue;
            cell.localScale = Vector3.one;
            TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
            bool hidden = txt != null && !txt.gameObject.activeSelf;
            if (hidden)
            {
                Image bg = cell.GetComponent<Image>();
                if (bg != null)
                {
                    if (goldenCoords.Contains(kv.Key) && goldenSp != null) bg.sprite = goldenSp;
                    else if (frostCoords.Contains(kv.Key) && frostSp != null) bg.sprite = frostSp;
                    else bg.sprite = hiddenSp;
                    bg.color = Color.white;
                    bg.raycastTarget = false;
                }
            }
            Button btn = cell.GetComponent<Button>();
            if (btn != null) btn.interactable = !hidden;
        }
    }

    void OnCellClicked(Vector2Int coord)
    {
        if (gameManager == null || !gameManager.CanInteract) return;
        if (!cellMap.TryGetValue(coord, out Transform cell) || cell == null) return;

        TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
        bool isHidden = txt == null || !txt.gameObject.activeSelf;

        if (!isTargetingHint)
        {
            if (!isHidden) ShowMeaningForCoord(coord);
            return;
        }

        if (!isHidden) return;

        if (!gameManager.SpendCoins(35, deferSave: true))
        {
            CancelTargetHintMode();
            gameManager.PromptCoinRefill(35);
            return;
        }

        CancelTargetHintMode();
        revealedHintCoords.Add(coord);
        RevealSingleHintCell(cell);
        gameManager.OnHintUsed();
        if (goldenCoords.Contains(coord) && !awardedGoldenCoords.Contains(coord))
        {
            awardedGoldenCoords.Add(coord);
            if (SoundManager.instance != null) SoundManager.instance.PlayGoldenChime();
            gameManager.OnGoldenTilesCollected(10);
        }
        if (frostCoords.Contains(coord) && !awardedFrostCoords.Contains(coord))
        {
            awardedFrostCoords.Add(coord);
            if (SoundManager.instance != null) SoundManager.instance.PlayFrostBreak();
            GameVFX.SpawnSparklesWorld(gameManager, cell.position, new Color(0.52f, 0.90f, 1f), 10);
            gameManager.OnFrostTilesShattered(10);
        }

        gameManager.ShowToast("Mở ô chỉ định -35 vàng", UITheme.GoldSoft);
        if (SoundManager.instance != null) SoundManager.instance.PlayHint();
        CheckWordsCompletedByHint();
        gameManager.SaveHintProgress();
    }

    void ShowMeaningForCoord(Vector2Int coord)
    {
        if (currentLevelData == null || currentLevelData.words == null) return;
        List<WordData> matches = new List<WordData>();
        foreach (WordData wd in currentLevelData.words)
        {
            if (wd == null || !foundWords.Contains(wd.word.ToUpper())) continue;
            for (int i = 0; i < wd.word.Length; i++)
            {
                int x = wd.startX + (wd.isVertical ? 0 : i);
                int y = wd.startY - (wd.isVertical ? i : 0);
                if (x == coord.x && y == coord.y)
                {
                    matches.Add(wd);
                    break;
                }
            }
        }
        if (matches.Count > 0 && gameManager != null)
            gameManager.ShowWordMeaningCard(matches);
    }

    public string SerializeHintCells()
    {
        var cells = new List<string>();
        foreach (Vector2Int coord in revealedHintCoords)
        {
            int paidSpecial = (awardedGoldenCoords.Contains(coord) ? 1 : 0)
                | (awardedFrostCoords.Contains(coord) ? 2 : 0);
            cells.Add(System.FormattableString.Invariant($"{coord.x}:{coord.y}:{paidSpecial}"));
        }
        return string.Join(",", cells);
    }

    public void RestoreHintCells(string savedCells)
    {
        foreach (string entry in savedCells.Split(','))
        {
            string[] parts = entry.Split(':');
            if (parts.Length < 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y))
                continue;
            var coord = new Vector2Int(x, y);
            if (!cellMap.TryGetValue(coord, out Transform cell) || !revealedHintCoords.Add(coord)) continue;
            if (parts.Length == 3 && int.TryParse(parts[2], out int paidSpecial))
            {
                if ((paidSpecial & 1) != 0) awardedGoldenCoords.Add(coord);
                if ((paidSpecial & 2) != 0) awardedFrostCoords.Add(coord);
            }
            TextMeshProUGUI text = cell.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null && !text.gameObject.activeSelf)
                RevealSingleHintCell(cell, animate: false);
        }
    }

    void RevealSingleHintCell(Transform chosenCell, bool animate = true)
    {
        if (chosenCell == null) return;
        TextMeshProUGUI chosenText = chosenCell.GetComponentInChildren<TextMeshProUGUI>(true);
        if (chosenText != null) chosenText.gameObject.SetActive(true);
        Image chosenBg = chosenCell.GetComponent<Image>();
        if (chosenBg != null)
        {
            Sprite hintedSp = UITheme.LoadProSprite("tile_hinted");
            if (hintedSp != null) chosenBg.sprite = hintedSp;
            chosenBg.color = Color.white;
            chosenBg.raycastTarget = false;
        }
        Button btn = chosenCell.GetComponent<Button>();
        if (btn != null) btn.interactable = false;
        if (animate) StartCoroutine(PopInCell(chosenCell));
    }

    List<Transform> GetHiddenCells()
    {
        List<Transform> hiddenCells = new List<Transform>();
        foreach (Transform cell in cellMap.Values)
        {
            if (cell == null) continue;
            TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null && !txt.gameObject.activeSelf)
                hiddenCells.Add(cell);
        }
        return hiddenCells;
    }

    IEnumerator PulseSelectableCells(List<Transform> cells)
    {
        while (isTargetingHint)
        {
            float scale = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
            foreach (Transform c in cells)
            {
                if (c == null) continue;
                TextMeshProUGUI txt = c.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null && !txt.gameObject.activeSelf)
                    c.localScale = Vector3.one * scale;
            }
            yield return null;
        }
    }

    public void UseMeaningClue()
    {
        if (gameManager == null || !gameManager.CanInteract || currentLevelData == null || currentLevelData.words == null) return;
        CancelTargetHintMode();

        WordData target = null;
        foreach (WordData wd in currentLevelData.words)
        {
            if (wd == null) continue;
            string key = wd.word.ToUpper();
            if (foundWords.Contains(key)) continue;
            if (!cluedWords.Contains(key))
            {
                target = wd;
                break;
            }
            if (target == null) target = wd;
        }

        if (target == null)
        {
            gameManager.ShowToast("Tất cả từ đã được giải!", new Color(0.3f, 0.85f, 0.95f));
            return;
        }

        bool isFree = !freeMeaningClueUsedThisLevel;
        if (!isFree && !gameManager.SpendCoins(10))
        {
            gameManager.PromptCoinRefill(10);
            return;
        }
        if (isFree) freeMeaningClueUsedThisLevel = true;

        cluedWords.Add(target.word.ToUpper());
        gameManager.OnMeaningClueUsed();

        string meaning = string.IsNullOrWhiteSpace(target.meaning) ? "Từ vựng tiếng Anh" : target.meaning.Trim();
        string costTag = isFree ? "Miễn phí" : "-10 vàng";
        gameManager.ShowToast($"Nghĩa ({target.word.Length} chữ): {meaning} ({costTag})", UITheme.GoldSoft);

        if (SoundManager.instance != null) SoundManager.instance.PlayHint();
        MobileHaptics.LightTick();

        List<Transform> wordCells = GetWordCells(target);
        if (wordCells.Count > 0 && gameObject.activeInHierarchy)
        {
            RestoreActiveClueCells();
            clueGlowRoutine = StartCoroutine(PulseClueWordCells(wordCells));
        }
    }

    void RestoreActiveClueCells()
    {
        if (clueGlowRoutine != null)
        {
            StopCoroutine(clueGlowRoutine);
            clueGlowRoutine = null;
        }
        if (activeClueCells != null)
        {
            foreach (Transform cell in activeClueCells)
            {
                if (cell == null) continue;
                cell.localScale = Vector3.one;
                Image bg = cell.GetComponent<Image>();
                if (bg != null) bg.color = Color.white;
            }
            activeClueCells = null;
        }
    }

    IEnumerator PulseClueWordCells(List<Transform> cells)
    {
        activeClueCells = new List<Transform>(cells);
        float elapsed = 0f;
        const float dur = 2.6f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * 7.5f);
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.90f, 0.52f, 1f), wave);
            float sc = 1f + 0.055f * wave;
            foreach (Transform cell in activeClueCells)
            {
                if (cell == null) continue;
                TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null && !txt.gameObject.activeSelf)
                {
                    Image bg = cell.GetComponent<Image>();
                    if (bg != null) bg.color = tint;
                    cell.localScale = Vector3.one * sc;
                }
            }
            yield return null;
        }
        RestoreActiveClueCells();
    }

    void CheckWordsCompletedByHint()
    {
        if (currentLevelData == null || currentLevelData.words == null) return;

        foreach (WordData wd in currentLevelData.words)
        {
            string key = wd.word.ToUpper();
            if (foundWords.Contains(key)) continue;

            List<Transform> wordCells = GetWordCells(wd);
            if (wordCells.Count != wd.word.Length) continue;

            bool allRevealed = true;
            foreach (Transform cell in wordCells)
            {
                TextMeshProUGUI txt = cell.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt == null || !txt.gameObject.activeSelf)
                {
                    allRevealed = false;
                    break;
                }
            }

            if (allRevealed)
            {
                CompleteWord(wd, playCorrectSound: true);
            }
        }
    }
}
