using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thiết kế lại toàn bộ giao diện Gameplay với bộ asset ProUI 3D bóng bẩy,
/// font tiếng Việt chuẩn 100%, căn chỉnh chính xác theo Safe Area và bố cục không bao giờ chồng lấn.
/// </summary>
public class GameplayUIPolish : MonoBehaviour
{
    GameManager gameManager;
    Canvas canvas;
    Image wordPanelImage;
    Transform wordPanelTransform;
    RectTransform wordPanelRect;
    TextMeshProUGUI wordPanelLabel;
    Coroutine wordPreviewRoutine;
    bool isWordOutcomeAnimating;
    string lastPreviewWord = "";
    Image progressFillImage;
    Coroutine progressRoutine;
    TextMeshProUGUI bonusJarCountText;
    Transform bonusJarTransform;
    Transform hintBtnTransform;
    GameObject hintNudgeRing;
    Coroutine hintNudgeRoutine;
    Image meaningClueCostBg;
    TextMeshProUGUI meaningClueCostText;
    GameObject bonusWordsPopup;
    TextMeshProUGUI bonusWordsListText;
    float safeTopOffset;
    float safeBottomOffset;
    AmbientEffectUI ambientEffect;
    GameObject modePillObj;
    Image modePillImage;
    TextMeshProUGUI modePillLabel;
    GameObject timeUpPopup;
    GameObject wordMeaningPopup;
    TextMeshProUGUI wordMeaningText;
    string activeMeaningSpeakWord;
    GameObject coinShopPopup;
    TextMeshProUGUI coinShopDescText;
    TextMeshProUGUI coinShopAdBtnText;
    Button coinShopAdBtn;
    GameObject winDoubleBtnObj;
    Button winDoubleBtn;
    TextMeshProUGUI winDoubleBtnText;
    readonly Image[] winStarImages = new Image[3];
    TextMeshProUGUI winSummaryText;
    TextMeshProUGUI winVocabRecapText;
    Image boardPanelImage;
    Image wheelFrameImage;
    GameObject clockIconObj;
    GameObject blitzBarObj;
    Image blitzFillImg;
    TextMeshProUGUI blitzLabel;
    GameObject comboBadgeObj;
    TextMeshProUGUI comboBadgeText;
    Coroutine comboBadgeRoutine;

    public void Initialize(GameManager manager)
    {
        gameManager = manager;
        canvas = (manager.coinText != null && manager.coinText.canvas != null)
            ? manager.coinText.canvas.rootCanvas
            : UITheme.FindRootCanvas(this);
        if (canvas == null) return;

        UITheme.NormalizeCanvasScaler(canvas);
        safeTopOffset = UITheme.GetSafeTopOffset(canvas);
        safeBottomOffset = UITheme.GetSafeBottomOffset(canvas);

        StyleBackground();
        ambientEffect = AmbientEffectUI.Attach(canvas.transform, AmbientEffectUI.Theme.WinterSnow);
        StyleTopHud();
        CreateModeAndTimerHud();
        StyleBoardAndWheel();
        CreateWordDisplay();
        CreateActionButtons();
        CreateBonusJarAndPopup();
        CreateTimeUpPopup();
        CreateWordMeaningPopup();
        CreateCoinShopPopup();
        CreateToast();
        PolishPausePanel();
        PolishWinPanel();

        // Đảm bảo thứ tự hiển thị lớp phủ chuẩn
        Transform tutorial = FindRect("HintTutorialGroup");
        if (tutorial != null) tutorial.SetAsLastSibling();
        Transform toast = canvas.transform.Find("GameplayToast");
        if (toast != null) toast.SetAsLastSibling();
        if (bonusWordsPopup != null) bonusWordsPopup.transform.SetAsLastSibling();
        if (wordMeaningPopup != null) wordMeaningPopup.transform.SetAsLastSibling();
        if (coinShopPopup != null) coinShopPopup.transform.SetAsLastSibling();
        if (timeUpPopup != null) timeUpPopup.transform.SetAsLastSibling();
        if (manager.pausePanel != null) manager.pausePanel.transform.SetAsLastSibling();
        if (manager.winPanel != null) manager.winPanel.transform.SetAsLastSibling();
        Transform fade = canvas.transform.Find("FadePanel");
        if (fade != null) fade.SetAsLastSibling();
    }

    public void SetAmbientTheme(int worldIndex)
    {
        if (ambientEffect == null) return;
        int clamped = Mathf.Clamp(worldIndex, 0, 7);
        ambientEffect.SetTheme((AmbientEffectUI.Theme)clamped);
    }

    public void ApplyEquippedBoardTheme()
    {
        int idx = PlayerProfile.GetEquippedTheme();
        var theme = PlayerProfile.Themes[idx];
        if (boardPanelImage != null) boardPanelImage.color = theme.boardTint;
        if (wheelFrameImage != null) wheelFrameImage.color = theme.wheelTint;
        if (gameManager != null && gameManager.inputController != null)
            gameManager.inputController.ApplyThemePalette(idx);
    }

    void StyleBackground()
    {
        RectTransform bg = FindRect("Background");
        if (bg == null) return;

        Image bgImg = bg.GetComponent<Image>();
        if (bgImg != null) bgImg.color = Color.white;

        if (canvas.transform.Find("GameplayVignette") == null)
        {
            GameObject vignette = UITheme.CreateImageObject("GameplayVignette", canvas.transform, UITheme.VignetteSprite, Color.white, sliced: false, raycastTarget: false);
            UITheme.Stretch(vignette.GetComponent<RectTransform>());
            vignette.transform.SetSiblingIndex(bg.GetSiblingIndex() + 1);
        }
    }

    void StyleTopHud()
    {
        Sprite headerSprite = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite coinSprite = UITheme.LoadProSprite("icon_coin");

        // 1. Viên thuốc Vàng góc trên bên trái (icon xu cute + font rõ nét)
        RectTransform coinsRect = FindRect("Coins");
        if (coinsRect != null)
        {
            if (canvas.transform.Find("CoinCapsuleBg") == null)
            {
                GameObject capsule = UITheme.CreateImageObject("CoinCapsuleBg", canvas.transform, headerSprite, Color.white, sliced: true, raycastTarget: true);
                RectTransform capRect = capsule.GetComponent<RectTransform>();
                capRect.anchorMin = capRect.anchorMax = new Vector2(0f, 1f);
                capRect.pivot = new Vector2(0f, 1f);
                capRect.anchoredPosition = new Vector2(34f, -30f - safeTopOffset);
                capRect.sizeDelta = new Vector2(284f, 88f);
                UITheme.AddShadow(capsule, new Color(0f, 0f, 0f, 0.40f), new Vector2(0f, -5f));
                capsule.transform.SetSiblingIndex(coinsRect.GetSiblingIndex());

                Button capBtn = capsule.AddComponent<Button>();
                capBtn.targetGraphic = capsule.GetComponent<Image>();
                capBtn.onClick.AddListener(() => gameManager.PromptCoinRefill(0));
                UITheme.AttachButtonJuice(capsule, 0.94f);

                Sprite plusBg = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackCircleSprite;
                GameObject plusDot = UITheme.CreateImageObject("PlusBadge", capsule.transform, plusBg, Color.white, sliced: true, raycastTarget: false);
                RectTransform pr = plusDot.GetComponent<RectTransform>();
                pr.anchorMin = pr.anchorMax = new Vector2(1f, 0.5f);
                pr.anchoredPosition = new Vector2(-26f, 0f);
                pr.sizeDelta = new Vector2(40f, 40f);
                TextMeshProUGUI plusTxt = UITheme.CreateText("Plus", plusDot.transform, "+", 28f, Color.white);
                UITheme.Stretch(plusTxt.rectTransform, 0f);
            }

            coinsRect.anchorMin = coinsRect.anchorMax = new Vector2(0f, 1f);
            coinsRect.pivot = new Vector2(0.5f, 0.5f);
            coinsRect.anchoredPosition = new Vector2(82f, -74f - safeTopOffset);
            coinsRect.sizeDelta = new Vector2(64f, 64f);
            Image coinImg = coinsRect.GetComponent<Image>();
            if (coinImg != null)
            {
                if (coinSprite != null) coinImg.sprite = coinSprite;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;
            }

            if (gameManager.coinText != null)
            {
                UITheme.ApplyCleanFont(gameManager.coinText);
                RectTransform txtRect = gameManager.coinText.rectTransform;
                txtRect.anchorMin = txtRect.anchorMax = new Vector2(0.5f, 0.5f);
                txtRect.pivot = new Vector2(0f, 0.5f);
                txtRect.anchoredPosition = new Vector2(44f, 0f);
                txtRect.sizeDelta = new Vector2(172f, 64f);
                gameManager.coinText.fontStyle = FontStyles.Bold;
                gameManager.coinText.fontSize = 36f;
                gameManager.coinText.alignment = TextAlignmentOptions.MidlineLeft;
                gameManager.coinText.color = UITheme.GoldSoft;
                gameManager.coinText.raycastTarget = false;
                UITheme.AddShadow(gameManager.coinText.gameObject, new Color(0f, 0f, 0f, 0.78f), new Vector2(2f, -2f));
            }
        }

        // 2. Nút Tạm dừng góc trên bên phải (icon 3D đồng nhất ProUI/btn_circle_pause)
        RectTransform pauseRect = FindRect("PauseButton");
        if (pauseRect != null)
        {
            pauseRect.anchorMin = pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.pivot = new Vector2(0.5f, 0.5f);
            pauseRect.anchoredPosition = new Vector2(-84f, -74f - safeTopOffset);
            pauseRect.sizeDelta = new Vector2(96f, 96f);
            Image pImg = pauseRect.GetComponent<Image>();
            if (pImg != null)
            {
                Sprite pauseSp = UITheme.LoadProSprite("btn_circle_pause");
                if (pauseSp != null) pImg.sprite = pauseSp;
                pImg.preserveAspect = true;
                pImg.color = Color.white;
            }
            UITheme.AddShadow(pauseRect.gameObject, new Color(0.10f, 0.04f, 0.02f, 0.45f), new Vector2(0f, -5f));
            UITheme.AttachButtonJuice(pauseRect.gameObject, 0.90f);

            foreach (TextMeshProUGUI stray in pauseRect.GetComponentsInChildren<TextMeshProUGUI>(true))
                stray.gameObject.SetActive(false);
        }

        // 3. Viên thuốc Chế độ / Đồng hồ đếm ngược đặt cân giữa CoinCapsule và PauseButton
        if (canvas.transform.Find("ModeStatusPill") == null)
        {
            Sprite pillSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            modePillObj = UITheme.CreateImageObject("ModeStatusPill", canvas.transform, pillSp, Color.white, sliced: true, raycastTarget: false);
            modePillImage = modePillObj.GetComponent<Image>();
            RectTransform mpRect = modePillObj.GetComponent<RectTransform>();
            mpRect.anchorMin = mpRect.anchorMax = new Vector2(0.5f, 1f);
            mpRect.pivot = new Vector2(0.5f, 0.5f);
            mpRect.anchoredPosition = new Vector2(88f, -74f - safeTopOffset);
            mpRect.sizeDelta = new Vector2(300f, 74f);
            UITheme.AddShadow(modePillObj, new Color(0f, 0f, 0f, 0.36f), new Vector2(0f, -5f));

            modePillLabel = UITheme.CreateText("ModePillLabel", modePillObj.transform, "", 28f, UITheme.GoldSoft);
            UITheme.Stretch(modePillLabel.rectTransform, 10f);
            UITheme.AddShadow(modePillLabel.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));
            modePillObj.SetActive(false);
        }

        // 4. Thẻ Tiêu đề Màn chơi + Thanh tiến độ (Đặt LevelInfoText LÀM CON trực tiếp của LevelHeaderCard để KHÔNG BAO GIỜ bị tụt lệch!)
        if (gameManager.levelInfoText != null)
        {
            float bannerY = -142f - safeTopOffset;
            RectTransform headerRect = canvas.transform.Find("LevelHeaderCard") as RectTransform;
            if (headerRect == null)
            {
                GameObject headerBg = UITheme.CreateImageObject("LevelHeaderCard", canvas.transform, headerSprite, Color.white, sliced: true, raycastTarget: false);
                headerRect = headerBg.GetComponent<RectTransform>();
                headerRect.anchorMin = headerRect.anchorMax = new Vector2(0.5f, 1f);
                headerRect.pivot = new Vector2(0.5f, 1f);
                headerRect.anchoredPosition = new Vector2(0f, bannerY);
                headerRect.sizeDelta = new Vector2(880f, 138f);
                UITheme.AddShadow(headerBg, new Color(0f, 0f, 0f, 0.38f), new Vector2(0f, -6f));
            }

            // Gắn LevelInfoText vào bên trong LevelHeaderCard, xóa sạch margin thừa từ scene
            gameManager.levelInfoText.transform.SetParent(headerRect, false);
            UITheme.ApplyCleanFont(gameManager.levelInfoText);
            RectTransform info = gameManager.levelInfoText.rectTransform;
            info.anchorMin = new Vector2(0f, 0.28f);
            info.anchorMax = new Vector2(1f, 1f);
            info.pivot = new Vector2(0.5f, 0.5f);
            info.offsetMin = new Vector2(26f, 2f);
            info.offsetMax = new Vector2(-26f, -10f);
            gameManager.levelInfoText.fontSize = 36f;
            gameManager.levelInfoText.enableAutoSizing = true;
            gameManager.levelInfoText.fontSizeMin = 28f;
            gameManager.levelInfoText.fontSizeMax = 36f;
            gameManager.levelInfoText.lineSpacing = 4f;
            gameManager.levelInfoText.fontStyle = FontStyles.Bold;
            gameManager.levelInfoText.alignment = TextAlignmentOptions.Center;
            gameManager.levelInfoText.color = Color.white;
            gameManager.levelInfoText.raycastTarget = false;
            UITheme.AddShadow(gameManager.levelInfoText.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));

            // Thanh tiến độ nằm gọn ở đáy LevelHeaderCard
            if (headerRect.Find("LevelProgressTrack") == null)
            {
                GameObject track = UITheme.CreateImageObject("LevelProgressTrack", headerRect, UITheme.FallbackRoundedSprite, new Color(0.02f, 0.08f, 0.14f, 0.88f), sliced: true, raycastTarget: false);
                RectTransform trackRect = track.GetComponent<RectTransform>();
                trackRect.anchorMin = new Vector2(0.14f, 0.10f);
                trackRect.anchorMax = new Vector2(0.86f, 0.23f);
                trackRect.offsetMin = Vector2.zero;
                trackRect.offsetMax = Vector2.zero;

                GameObject fill = UITheme.CreateImageObject("LevelProgressFill", track.transform, UITheme.FallbackRoundedSprite, UITheme.Emerald, sliced: true, raycastTarget: false);
                RectTransform fillRect = fill.GetComponent<RectTransform>();
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.offsetMin = new Vector2(2f, 2f);
                fillRect.offsetMax = new Vector2(-2f, -2f);

                progressFillImage = fill.GetComponent<Image>();
                progressFillImage.type = Image.Type.Filled;
                progressFillImage.fillMethod = Image.FillMethod.Horizontal;
                progressFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                progressFillImage.fillAmount = 0f;
            }
        }
    }

    void StyleBoardAndWheel()
    {
        // Khung bảng ô chữ kính mờ viền vàng ấm (ProUI/panel_board_glass)
        RectTransform board = FindRect("TopBoardArea");
        if (board != null)
        {
            board.anchorMin = board.anchorMax = new Vector2(0.5f, 1f);
            board.pivot = new Vector2(0.5f, 0.5f);
            board.anchoredPosition = new Vector2(0f, -622f - safeTopOffset * 0.7f);
            board.sizeDelta = new Vector2(920f, 610f);

            Image panel = board.GetComponent<Image>();
            if (panel == null) panel = board.gameObject.AddComponent<Image>();
            Sprite boardSp = UITheme.LoadProSprite("panel_board_glass") ?? UITheme.FallbackRoundedSprite;
            panel.sprite = boardSp;
            panel.type = Image.Type.Sliced;
            panel.color = Color.white;
            panel.raycastTarget = false;
            boardPanelImage = panel;
            UITheme.AddShadow(board.gameObject, new Color(0f, 0f, 0f, 0.36f), new Vector2(0f, -10f));
        }

        // Vùng kéo nối chữ phía dưới
        RectTransform inputArea = FindRect("BottomInputArea");
        if (inputArea != null)
        {
            inputArea.anchorMin = new Vector2(0f, 0f);
            inputArea.anchorMax = new Vector2(1f, 0f);
            inputArea.pivot = new Vector2(0.5f, 0.5f);
            inputArea.anchoredPosition = new Vector2(0f, 415f + safeBottomOffset);
            inputArea.sizeDelta = new Vector2(0f, 660f);
        }

        // Vòng tròn chữ cái dùng khung gỗ-vàng-kem cao cấp (ProUI/wheel_frame)
        RectTransform circle = FindRect("LetterCircle");
        if (circle != null)
        {
            circle.sizeDelta = new Vector2(600f, 600f);
            Image circleImage = circle.GetComponent<Image>();
            if (circleImage != null)
            {
                Sprite wheelSp = UITheme.LoadProSprite("wheel_frame") ?? UITheme.FallbackCircleSprite;
                circleImage.sprite = wheelSp;
                circleImage.type = Image.Type.Simple;
                circleImage.preserveAspect = true;
                circleImage.color = Color.white;
                wheelFrameImage = circleImage;
            }
            UITheme.AddShadow(circle.gameObject, new Color(0.05f, 0.08f, 0.14f, 0.48f), new Vector2(0f, -12f));
        }

        RectTransform tutorial = FindRect("TutorialPopup");
        if (tutorial != null)
        {
            tutorial.localScale = Vector3.one * 0.44f;
            tutorial.anchoredPosition = new Vector2(170f, -545f);
        }
        RectTransform hand = FindRect("TutorialHand");
        if (hand != null) hand.anchoredPosition = new Vector2(360f, -775f);
    }

    void CreateWordDisplay()
    {
        if (canvas.transform.Find("CurrentWordPanel") != null) return;

        Sprite idleSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject panel = UITheme.CreateImageObject("CurrentWordPanel", canvas.transform, idleSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        SetBottomRect(rect, new Vector2(0.5f, 0f), new Vector2(0f, 775f + safeBottomOffset), new Vector2(430f, 84f));
        wordPanelRect = rect;
        wordPanelTransform = panel.transform;
        wordPanelImage = panel.GetComponent<Image>();
        UITheme.AddShadow(panel, new Color(0f, 0f, 0f, 0.38f), new Vector2(0f, -5f));

        wordPanelLabel = UITheme.CreateText("CurrentWordText", panel.transform, "KÉO ĐỂ NỐI CHỮ", 29f, new Color(1f, 1f, 1f, 0.85f));
        UITheme.Stretch(wordPanelLabel.rectTransform, 18f);
        UITheme.AddShadow(wordPanelLabel.gameObject, new Color(0f, 0f, 0f, 0.65f), new Vector2(2f, -2f));
        gameManager.inputController.SetCurrentWordText(wordPanelLabel, OnCurrentWordChanged, OnCurrentWordOutcome);
    }

    void OnCurrentWordChanged(string word)
    {
        bool active = !string.IsNullOrEmpty(word);
        if (!active && isWordOutcomeAnimating)
            return;

        if (active && isWordOutcomeAnimating)
        {
            if (wordPreviewRoutine != null)
            {
                StopCoroutine(wordPreviewRoutine);
                wordPreviewRoutine = null;
            }
            isWordOutcomeAnimating = false;
            if (wordPanelRect != null)
                wordPanelRect.anchoredPosition = new Vector2(0f, 775f + safeBottomOffset);
        }

        if (wordPanelImage != null)
        {
            Sprite activeSp = UITheme.LoadProSprite("btn_gold_ribbon");
            Sprite idleSp = UITheme.LoadProSprite("panel_glass_header");
            if (activeSp != null && idleSp != null)
            {
                wordPanelImage.sprite = active ? activeSp : idleSp;
                wordPanelImage.type = Image.Type.Sliced;
                wordPanelImage.color = Color.white;
            }
        }
        if (wordPanelRect != null)
        {
            float targetW = active ? Mathf.Clamp(170f + word.Length * 56f, 260f, 760f) : 430f;
            wordPanelRect.sizeDelta = new Vector2(targetW, 84f);
        }
        if (wordPanelLabel != null)
        {
            wordPanelLabel.color = active ? UITheme.WoodDark : new Color(1f, 1f, 1f, 0.84f);
            wordPanelLabel.characterSpacing = active ? 12f : 0f;
            wordPanelLabel.fontSize = active ? 39f : 28f;
        }
        if (wordPanelTransform != null)
        {
            if (active && word != lastPreviewWord && gameObject.activeInHierarchy)
            {
                if (wordPreviewRoutine != null) StopCoroutine(wordPreviewRoutine);
                wordPreviewRoutine = StartCoroutine(PunchWordPreviewRoutine());
            }
            else if (!active)
            {
                wordPanelTransform.localScale = Vector3.one;
            }
        }
        lastPreviewWord = word ?? "";
    }

    IEnumerator PunchWordPreviewRoutine()
    {
        float elapsed = 0f;
        const float dur = 0.14f;
        while (elapsed < dur)
        {
            if (wordPanelTransform == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float scale = 1.04f + 0.10f * Mathf.Sin(t * Mathf.PI);
            wordPanelTransform.localScale = Vector3.one * scale;
            yield return null;
        }
        if (wordPanelTransform != null) wordPanelTransform.localScale = Vector3.one * 1.04f;
        wordPreviewRoutine = null;
    }

    void OnCurrentWordOutcome(SwipeOutcome outcome)
    {
        if (wordPanelTransform == null || !gameObject.activeInHierarchy) return;
        if (outcome == SwipeOutcome.Cancel)
        {
            isWordOutcomeAnimating = false;
            OnCurrentWordChanged("");
            return;
        }
        if (wordPreviewRoutine != null) StopCoroutine(wordPreviewRoutine);
        wordPreviewRoutine = StartCoroutine(WordPreviewOutcomeRoutine(outcome));
    }

    IEnumerator WordPreviewOutcomeRoutine(SwipeOutcome outcome)
    {
        isWordOutcomeAnimating = true;
        Vector2 basePos = new Vector2(0f, 775f + safeBottomOffset);

        Color flashCol = Color.white;
        if (outcome == SwipeOutcome.Correct) flashCol = new Color(0.45f, 1f, 0.65f, 1f);
        else if (outcome == SwipeOutcome.Bonus) flashCol = new Color(1f, 0.88f, 0.35f, 1f);
        else if (outcome == SwipeOutcome.Duplicate) flashCol = new Color(0.55f, 0.90f, 1f, 1f);
        else if (outcome == SwipeOutcome.Wrong) flashCol = new Color(1f, 0.45f, 0.42f, 1f);

        if (wordPanelImage != null) wordPanelImage.color = flashCol;

        float dur = outcome == SwipeOutcome.Wrong ? 0.28f : 0.22f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            if (wordPanelRect == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            if (outcome == SwipeOutcome.Wrong)
            {
                float shake = Mathf.Sin(t * Mathf.PI * 5f) * 18f * (1f - t);
                wordPanelRect.anchoredPosition = basePos + new Vector2(shake, 0f);
                wordPanelTransform.localScale = Vector3.one * Mathf.Lerp(1.04f, 0.94f, t);
            }
            else
            {
                wordPanelRect.anchoredPosition = basePos;
                wordPanelTransform.localScale = Vector3.one * (1.04f + 0.14f * Mathf.Sin(t * Mathf.PI));
            }
            yield return null;
        }

        if (wordPanelRect != null) wordPanelRect.anchoredPosition = basePos;
        isWordOutcomeAnimating = false;
        wordPreviewRoutine = null;
        lastPreviewWord = "";
        if (wordPanelLabel != null) wordPanelLabel.text = "KÉO ĐỂ NỐI CHỮ";
        OnCurrentWordChanged("");
    }

    void CreateActionButtons()
    {
        float yPos = 98f + safeBottomOffset;

        // 1. Nút ĐẢO CHỮ (góc dưới trái — icon mũi tên xoay 3D xanh dương ProUI/btn_circle_shuffle)
        if (canvas.transform.Find("ShuffleButton") == null)
        {
            Sprite shufSp = UITheme.LoadProSprite("btn_circle_shuffle") ?? UITheme.FallbackCircleSprite;
            GameObject btnObj = UITheme.CreateImageObject("ShuffleButton", canvas.transform, shufSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            SetBottomRect(rect, new Vector2(0f, 0f), new Vector2(104f, yPos), new Vector2(132f, 132f));
            btnObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(btnObj, new Color(0.03f, 0.12f, 0.22f, 0.50f), new Vector2(0f, -7f));

            Button button = btnObj.AddComponent<Button>();
            button.targetGraphic = btnObj.GetComponent<Image>();
            button.onClick.AddListener(gameManager.inputController.ShuffleLetters);
            UITheme.AttachButtonJuice(btnObj, 0.90f);
        }

        // 2. Nút GỢI Ý (góc dưới phải — icon bóng đèn vàng 3D ProUI/btn_circle_hint + nhãn giá 25)
        RectTransform hintRect = FindRect("HintButton");
        if (hintRect != null)
        {
            hintBtnTransform = hintRect;
            SetBottomRect(hintRect, new Vector2(1f, 0f), new Vector2(-104f, yPos), new Vector2(132f, 132f));
            Image hImg = hintRect.GetComponent<Image>();
            if (hImg != null)
            {
                Sprite hintSp = UITheme.LoadProSprite("btn_circle_hint");
                if (hintSp != null) hImg.sprite = hintSp;
                hImg.preserveAspect = true;
                hImg.color = Color.white;
            }
            UITheme.AddShadow(hintRect.gameObject, new Color(0.18f, 0.08f, 0f, 0.50f), new Vector2(0f, -7f));
            UITheme.AttachButtonJuice(hintRect.gameObject, 0.90f);

            if (hintRect.Find("HintNudgeRing") == null)
            {
                hintNudgeRing = UITheme.CreateImageObject("HintNudgeRing", hintRect, UITheme.RingSprite, new Color(1f, 0.88f, 0.30f, 0.92f), false, false);
                RectTransform nr = hintNudgeRing.GetComponent<RectTransform>();
                nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f);
                nr.sizeDelta = new Vector2(150f, 150f);
                hintNudgeRing.SetActive(false);
            }

            if (hintRect.Find("HintCostBadge") == null)
            {
                Sprite badgeSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
                GameObject badge = UITheme.CreateImageObject("HintCostBadge", hintRect, badgeSp, Color.white, sliced: true, raycastTarget: false);
                RectTransform bRect = badge.GetComponent<RectTransform>();
                bRect.anchorMin = bRect.anchorMax = new Vector2(1f, 0f);
                bRect.pivot = new Vector2(0.5f, 0.5f);
                bRect.anchoredPosition = new Vector2(-8f, 6f);
                bRect.sizeDelta = new Vector2(78f, 40f);

                TextMeshProUGUI costLabel = UITheme.CreateText("CostText", badge.transform, "25", 24f, UITheme.GoldSoft);
                UITheme.Stretch(costLabel.rectTransform, 2f);
            }
        }

        // 3. Nút GỢI Ý CHỈ ĐỊNH (phía trên nút Gợi ý bên phải — chọn trực tiếp ô muốn mở, giá 35)
        if (canvas.transform.Find("TargetHintButton") == null)
        {
            Sprite targetSp = UITheme.LoadProSprite("btn_circle_target_hint") ?? UITheme.FallbackCircleSprite;
            GameObject targetObj = UITheme.CreateImageObject("TargetHintButton", canvas.transform, targetSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform tRect = targetObj.GetComponent<RectTransform>();
            SetBottomRect(tRect, new Vector2(1f, 0f), new Vector2(-104f, 246f + safeBottomOffset), new Vector2(118f, 118f));
            targetObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(targetObj, new Color(0.14f, 0.06f, 0.25f, 0.45f), new Vector2(0f, -7f));

            Button tBtn = targetObj.AddComponent<Button>();
            tBtn.targetGraphic = targetObj.GetComponent<Image>();
            if (gameManager != null && gameManager.boardController != null)
                tBtn.onClick.AddListener(gameManager.boardController.ToggleTargetHintMode);
            UITheme.AttachButtonJuice(targetObj, 0.90f);

            Sprite badgeSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject badge = UITheme.CreateImageObject("TargetCostBadge", tRect, badgeSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform bRect = badge.GetComponent<RectTransform>();
            bRect.anchorMin = bRect.anchorMax = new Vector2(1f, 0f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(-8f, 6f);
            bRect.sizeDelta = new Vector2(74f, 38f);

            TextMeshProUGUI costLabel = UITheme.CreateText("TargetCostText", badge.transform, "35", 23f, UITheme.GoldSoft);
            UITheme.Stretch(costLabel.rectTransform, 2f);
        }

        // 4. Nút TÊN LỬA (mở trọn 1 từ hoàn chỉnh, đặt phía trên nút Gợi ý Chỉ Định, giá 60)
        if (canvas.transform.Find("RocketHintButton") == null)
        {
            Sprite rockSp = UITheme.LoadProSprite("btn_circle_rocket") ?? UITheme.FallbackCircleSprite;
            GameObject rockObj = UITheme.CreateImageObject("RocketHintButton", canvas.transform, rockSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform rRect = rockObj.GetComponent<RectTransform>();
            SetBottomRect(rRect, new Vector2(1f, 0f), new Vector2(-104f, 384f + safeBottomOffset), new Vector2(110f, 110f));
            rockObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(rockObj, new Color(0.22f, 0.06f, 0.02f, 0.45f), new Vector2(0f, -7f));

            Button rBtn = rockObj.AddComponent<Button>();
            rBtn.targetGraphic = rockObj.GetComponent<Image>();
            if (gameManager != null && gameManager.boardController != null)
                rBtn.onClick.AddListener(gameManager.boardController.UseRocketRevealWord);
            UITheme.AttachButtonJuice(rockObj, 0.90f);

            Sprite badgeSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject badge = UITheme.CreateImageObject("RocketCostBadge", rRect, badgeSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform bRect = badge.GetComponent<RectTransform>();
            bRect.anchorMin = bRect.anchorMax = new Vector2(1f, 0f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(-8f, 6f);
            bRect.sizeDelta = new Vector2(72f, 36f);

            TextMeshProUGUI costLabel = UITheme.CreateText("RocketCostText", badge.transform, "60", 22f, UITheme.GoldSoft);
            UITheme.Stretch(costLabel.rectTransform, 2f);
        }

        // 5. Nút GỢI Ý NGHĨA SONG NGỮ (bên trái phía trên Hũ Từ Ẩn — lần đầu FREE mỗi màn, sau đó 10 vàng)
        if (canvas.transform.Find("MeaningClueButton") == null)
        {
            Sprite bookSp = UITheme.LoadProSprite("btn_circle_book") ?? UITheme.FallbackCircleSprite;
            GameObject clueObj = UITheme.CreateImageObject("MeaningClueButton", canvas.transform, bookSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform mRect = clueObj.GetComponent<RectTransform>();
            SetBottomRect(mRect, new Vector2(0f, 0f), new Vector2(104f, 384f + safeBottomOffset), new Vector2(112f, 112f));
            clueObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(clueObj, new Color(0.14f, 0.08f, 0.02f, 0.45f), new Vector2(0f, -7f));

            Button mBtn = clueObj.AddComponent<Button>();
            mBtn.targetGraphic = clueObj.GetComponent<Image>();
            if (gameManager != null && gameManager.boardController != null)
                mBtn.onClick.AddListener(gameManager.boardController.UseMeaningClue);
            UITheme.AttachButtonJuice(clueObj, 0.90f);

            Sprite badgeSp = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject badge = UITheme.CreateImageObject("MeaningCostBadge", mRect, badgeSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform bRect = badge.GetComponent<RectTransform>();
            bRect.anchorMin = bRect.anchorMax = new Vector2(1f, 0f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(-4f, 6f);
            bRect.sizeDelta = new Vector2(86f, 36f);
            meaningClueCostBg = badge.GetComponent<Image>();

            meaningClueCostText = UITheme.CreateText("MeaningCostText", badge.transform, "FREE", 20f, Color.white);
            UITheme.Stretch(meaningClueCostText.rectTransform, 2f);
        }
    }

    void CreateModeAndTimerHud()
    {
        if (modePillObj != null && clockIconObj == null)
        {
            Sprite clockSp = UITheme.LoadProSprite("icon_clock");
            if (clockSp != null)
            {
                clockIconObj = UITheme.CreateImageObject("ClockIcon", modePillObj.transform, clockSp, Color.white, false, false);
                RectTransform cr = clockIconObj.GetComponent<RectTransform>();
                cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
                cr.anchoredPosition = new Vector2(28f, 0f);
                cr.sizeDelta = new Vector2(36f, 36f);
                clockIconObj.GetComponent<Image>().preserveAspect = true;
                clockIconObj.SetActive(false);
            }
        }

        if (canvas.transform.Find("BlitzSpeedBar") == null)
        {
            Sprite hdrSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            blitzBarObj = UITheme.CreateImageObject("BlitzSpeedBar", canvas.transform, hdrSp, Color.white, true, false);
            RectTransform br = blitzBarObj.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 1f);
            br.anchoredPosition = new Vector2(0f, -284f - safeTopOffset);
            br.sizeDelta = new Vector2(720f, 44f);

            GameObject track = UITheme.CreateImageObject("Track", blitzBarObj.transform, UITheme.FallbackRoundedSprite, new Color(0.02f, 0.08f, 0.14f, 0.85f), true, false);
            RectTransform tr = track.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.32f, 0.20f);
            tr.anchorMax = new Vector2(0.96f, 0.80f);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;

            GameObject fill = UITheme.CreateImageObject("Fill", track.transform, UITheme.FallbackRoundedSprite, UITheme.GoldSoft, true, false);
            UITheme.Stretch(fill.GetComponent<RectTransform>(), 2f);
            blitzFillImg = fill.GetComponent<Image>();
            blitzFillImg.type = Image.Type.Filled;
            blitzFillImg.fillMethod = Image.FillMethod.Horizontal;
            blitzFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            blitzFillImg.fillAmount = 0f;

            blitzLabel = UITheme.CreateText("BlitzTxt", blitzBarObj.transform, "TỐC ĐỘ x0", 22f, UITheme.GoldSoft);
            RectTransform lr = blitzLabel.rectTransform;
            lr.anchorMin = new Vector2(0f, 0f);
            lr.anchorMax = new Vector2(0.31f, 1f);
            lr.offsetMin = new Vector2(12f, 2f);
            lr.offsetMax = new Vector2(-4f, -2f);
            blitzBarObj.SetActive(false);
        }

        if (canvas.transform.Find("ComboStreakBanner") == null)
        {
            Sprite ribSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            comboBadgeObj = UITheme.CreateImageObject("ComboStreakBanner", canvas.transform, ribSp, Color.white, true, false);
            RectTransform cr = comboBadgeObj.GetComponent<RectTransform>();
            SetBottomRect(cr, new Vector2(0.5f, 0f), new Vector2(0f, 868f + safeBottomOffset), new Vector2(360f, 64f));
            comboBadgeText = UITheme.CreateText("ComboTxt", comboBadgeObj.transform, "", 28f, UITheme.WoodDark);
            UITheme.Stretch(comboBadgeText.rectTransform, 6f);
            comboBadgeObj.SetActive(false);
        }
    }

    public void UpdateBlitzBar(float fillRatio, int streak, bool visible)
    {
        if (blitzBarObj == null) return;
        blitzBarObj.SetActive(visible);
        if (!visible) return;
        if (blitzFillImg != null) blitzFillImg.fillAmount = Mathf.Clamp01(fillRatio);
        if (blitzLabel != null)
            blitzLabel.text = streak > 0 ? $"CHUỖI x{streak}" : "ĐỒNG HỒ 12s";
    }

    public void ShowComboBanner(int combo)
    {
        if (comboBadgeObj == null || comboBadgeText == null || combo < 2 || !gameObject.activeInHierarchy) return;
        comboBadgeText.text = combo >= 5 ? $"SIÊU ĐỈNH x{combo}!" : (combo >= 3 ? $"CHÁY HẾT MÌNH x{combo}!" : $"COMBO x{combo}!");
        if (comboBadgeRoutine != null) StopCoroutine(comboBadgeRoutine);
        comboBadgeRoutine = StartCoroutine(ComboBannerRoutine());
    }

    public void UpdateFeverState(int combo)
    {
        if (combo >= 2)
        {
            ShowComboBanner(combo);
            if (canvas != null)
            {
                string praise = combo >= 5 ? "SIÊU ĐỈNH!" : (combo == 4 ? "XUẤT SẮC!" : (combo == 3 ? "TUYỆT VỜI!" : "TỐT LẮM!"));
                Color tint = combo >= 4 ? new Color(1f, 0.62f, 0.24f, 1f) : (combo == 3 ? UITheme.GoldSoft : new Color(0.56f, 0.98f, 0.68f, 1f));
                GameVFX.SpawnPraiseCallout(this, canvas.transform, new Vector2(0f, 320f), praise, tint);
            }
        }
        else if (comboBadgeObj != null && comboBadgeObj.activeSelf)
        {
            if (comboBadgeRoutine != null)
            {
                StopCoroutine(comboBadgeRoutine);
                comboBadgeRoutine = null;
            }
            comboBadgeObj.SetActive(false);
        }
    }

    public void UpdateMeaningClueBadge(bool hasFree)
    {
        if (meaningClueCostText != null)
        {
            meaningClueCostText.text = hasFree ? "FREE" : "10";
            meaningClueCostText.color = hasFree ? Color.white : UITheme.GoldSoft;
            meaningClueCostText.fontSize = hasFree ? 20f : 22f;
        }
        if (meaningClueCostBg != null)
        {
            Sprite sp = UITheme.LoadProSprite(hasFree ? "btn_emerald_pill" : "panel_glass_header");
            if (sp != null) meaningClueCostBg.sprite = sp;
        }
    }

    public RectTransform GetBonusJarRect() => bonusJarTransform as RectTransform;

    public void SetHintNudgeActive(bool active)
    {
        if (hintNudgeRoutine != null)
        {
            StopCoroutine(hintNudgeRoutine);
            hintNudgeRoutine = null;
        }
        if (hintNudgeRing != null)
            hintNudgeRing.SetActive(active);
        if (active && hintBtnTransform != null && gameObject.activeInHierarchy)
            hintNudgeRoutine = StartCoroutine(HintNudgePulseRoutine());
        else if (hintBtnTransform != null)
            hintBtnTransform.localScale = Vector3.one;
    }

    IEnumerator HintNudgePulseRoutine()
    {
        UIButtonJuice juice = hintBtnTransform != null ? hintBtnTransform.GetComponent<UIButtonJuice>() : null;
        while (hintNudgeRing != null && hintNudgeRing.activeSelf)
        {
            float s = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f));
            if (hintBtnTransform != null && (juice == null || !juice.IsPressed))
                hintBtnTransform.localScale = Vector3.one * s;
            if (hintNudgeRing != null)
            {
                float ringS = 1f + 0.16f * Mathf.Sin(Time.unscaledTime * 4.5f);
                hintNudgeRing.transform.localScale = Vector3.one * ringS;
            }
            yield return null;
        }
    }

    public void PlayWinConfetti()
    {
        if (canvas != null && gameObject.activeInHierarchy)
            GameVFX.SpawnConfettiBurst(this, canvas.transform, 42);
    }

    IEnumerator ComboBannerRoutine()
    {
        comboBadgeObj.SetActive(true);
        comboBadgeObj.transform.SetAsLastSibling();
        comboBadgeObj.transform.localScale = Vector3.one * 0.7f;
        float e = 0f;
        while (e < 0.18f)
        {
            e += Time.unscaledDeltaTime;
            comboBadgeObj.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.08f, Mathf.Clamp01(e / 0.18f));
            yield return null;
        }
        comboBadgeObj.transform.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(1.1f);
        comboBadgeObj.SetActive(false);
        comboBadgeRoutine = null;
    }

    public void ConfigureModeHeader(LevelData level, bool isTimed, bool isDaily)
    {
        if (modePillObj == null || modePillLabel == null) return;
        string mode = level != null && !string.IsNullOrEmpty(level.mode) ? level.mode : "normal";
        if (clockIconObj != null) clockIconObj.SetActive(isTimed);

        if (modePillLabel != null)
        {
            RectTransform lr = modePillLabel.rectTransform;
            lr.offsetMin = new Vector2(isTimed ? 54f : 10f, 10f);
        }

        if (isTimed)
        {
            modePillObj.SetActive(true);
            modePillLabel.color = Color.white;
        }
        else if (gameManager != null && gameManager.IsEndlessMode)
        {
            modePillObj.SetActive(true);
            modePillLabel.text = $"VÔ TẬN  •  KỶ LỤC {PlayerProfile.GetBestEndlessStreak()}";
            modePillLabel.color = new Color(1f, 0.88f, 0.56f);
        }
        else if (isDaily)
        {
            modePillObj.SetActive(true);
            modePillLabel.text = "THỬ THÁCH NGÀY";
            modePillLabel.color = UITheme.Emerald;
        }
        else if (mode == "frost")
        {
            modePillObj.SetActive(true);
            modePillLabel.text = "MÀN BĂNG GIÁ (+10)";
            modePillLabel.color = new Color(0.58f, 0.92f, 1f);
        }
        else if (mode == "blitz")
        {
            modePillObj.SetActive(true);
            modePillLabel.text = "CHUỖI TỐC ĐỘ (12s)";
            modePillLabel.color = UITheme.GoldSoft;
        }
        else if (mode == "golden")
        {
            modePillObj.SetActive(true);
            modePillLabel.text = "MÀN Ô VÀNG (+10)";
            modePillLabel.color = UITheme.GoldSoft;
        }
        else if (mode == "boss")
        {
            modePillObj.SetActive(true);
            modePillLabel.text = "TRÙM CHƯƠNG (+15)";
            modePillLabel.color = new Color(0.88f, 0.72f, 1f);
        }
        else
        {
            modePillObj.SetActive(false);
        }
    }

    public void UpdateTimerUI(float remaining, float total)
    {
        if (modePillObj == null || modePillLabel == null || gameManager == null || !gameManager.IsTimedMode) return;
        modePillObj.SetActive(true);
        int secs = Mathf.Max(0, Mathf.CeilToInt(remaining));
        int min = secs / 60;
        int sec = secs % 60;
        modePillLabel.text = $"THỜI GIAN  {min:00}:{sec:00}";
        modePillLabel.color = secs <= 20 ? new Color(1f, 0.48f, 0.45f) : Color.white;
    }

    void CreateTimeUpPopup()
    {
        if (canvas.transform.Find("TimeUpPopup") != null) return;
        timeUpPopup = UITheme.CreateImageObject("TimeUpPopup", canvas.transform, null, UITheme.BackdropDim, sliced: false, raycastTarget: true);
        UITheme.Stretch(timeUpPopup.GetComponent<RectTransform>());

        Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
        GameObject card = UITheme.CreateImageObject("TimeUpCard", timeUpPopup.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(840f, 700f);
        UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.54f), new Vector2(0f, -14f));

        Sprite ribbonSp = UITheme.LoadProSprite("btn_coral_pill") ?? UITheme.FallbackRoundedSprite;
        GameObject ribbon = UITheme.CreateImageObject("TimeUpRibbon", card.transform, ribbonSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rRect = ribbon.GetComponent<RectTransform>();
        rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 1f);
        rRect.pivot = new Vector2(0.5f, 0.5f);
        rRect.anchoredPosition = new Vector2(0f, -6f);
        rRect.sizeDelta = new Vector2(460f, 94f);
        TextMeshProUGUI rTxt = UITheme.CreateText("RibbonTxt", ribbon.transform, "HẾT GIỜ!", 42f, Color.white);
        UITheme.Stretch(rTxt.rectTransform, 8f);

        TextMeshProUGUI desc = UITheme.CreateText("Desc", card.transform, "Thời gian đếm ngược đã kết thúc!\nBạn có thể mua thêm 30 giây hoặc thử lại màn chơi.", 30f, UITheme.WoodDark, FontStyles.Normal);
        RectTransform dRect = desc.rectTransform;
        dRect.anchorMin = new Vector2(0f, 0.54f);
        dRect.anchorMax = new Vector2(1f, 0.84f);
        dRect.offsetMin = new Vector2(54f, 0f);
        dRect.offsetMax = new Vector2(-54f, 0f);

        CreatePopupPillButton(card.transform, "ExtendBtn", "+30 GIÂY  (30 VÀNG)", "btn_emerald_pill", new Vector2(0f, 6f), new Vector2(540f, 92f), () => gameManager.ExtendTimedModeCoins());
        if (AdRewardService.IsAvailable)
            CreatePopupPillButton(card.transform, "ExtendFreeAdBtn", "+30 GIÂY MIỄN PHÍ (XEM QC)", "btn_gold_ribbon", new Vector2(0f, -104f), new Vector2(540f, 88f), () => gameManager.ExtendTimedModeFreeAd(), darkText: true);
        CreatePopupPillButton(card.transform, "RetryBtn", "CHƠI LẠI", "btn_coral_pill", new Vector2(-150f, -220f), new Vector2(260f, 84f), () => gameManager.ReplayCurrentLevel());
        CreatePopupPillButton(card.transform, "MapBtn", "BẢN ĐỒ", "btn_sky_pill", new Vector2(150f, -220f), new Vector2(260f, 84f), () => gameManager.GoToLevelSelection());

        timeUpPopup.SetActive(false);
    }

    GameObject CreatePopupOverlayWithBackdrop(string name, UnityEngine.Events.UnityAction onBackdropClick)
    {
        GameObject overlay = new GameObject(name, typeof(RectTransform));
        overlay.layer = canvas.gameObject.layer;
        overlay.transform.SetParent(canvas.transform, false);
        UITheme.Stretch(overlay.GetComponent<RectTransform>());

        GameObject backdrop = UITheme.CreateImageObject("DimBackdrop", overlay.transform, null, UITheme.BackdropDim, sliced: false, raycastTarget: true);
        UITheme.Stretch(backdrop.GetComponent<RectTransform>());
        Button dimBtn = backdrop.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(onBackdropClick);
        return overlay;
    }

    void CreateWordMeaningPopup()
    {
        if (canvas.transform.Find("WordMeaningPopup") != null) return;
        wordMeaningPopup = CreatePopupOverlayWithBackdrop("WordMeaningPopup", HideWordMeaningPopup);

        Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
        GameObject card = UITheme.CreateImageObject("MeaningCard", wordMeaningPopup.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform cr = card.GetComponent<RectTransform>();
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
        cr.sizeDelta = new Vector2(820f, 520f);
        UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.50f), new Vector2(0f, -14f));

        Sprite ribSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
        GameObject rib = UITheme.CreateImageObject("MeaningRibbon", card.transform, ribSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rr = rib.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
        rr.pivot = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = new Vector2(0f, -6f);
        rr.sizeDelta = new Vector2(460f, 88f);
        TextMeshProUGUI rTxt = UITheme.CreateText("RibTxt", rib.transform, "TRA TỪ SONG NGỮ", 34f, UITheme.WoodDark);
        UITheme.Stretch(rTxt.rectTransform, 6f);

        wordMeaningText = UITheme.CreateText("MeaningText", card.transform, "", 32f, UITheme.WoodDark, FontStyles.Normal);
        RectTransform mr = wordMeaningText.rectTransform;
        mr.anchorMin = new Vector2(0f, 0.28f);
        mr.anchorMax = new Vector2(1f, 0.82f);
        mr.offsetMin = new Vector2(54f, 6f);
        mr.offsetMax = new Vector2(-54f, -6f);
        wordMeaningText.lineSpacing = 12f;

        CreatePopupPillButton(card.transform, "SpeakMeaningBtn", "NGHE PHÁT ÂM", "btn_sky_pill", new Vector2(-175f, -172f), new Vector2(310f, 88f), () => WordPronouncer.Speak(activeMeaningSpeakWord));
        CreatePopupPillButton(card.transform, "CloseMeaningBtn", "ĐÃ HIỂU", "btn_emerald_pill", new Vector2(175f, -172f), new Vector2(310f, 88f), HideWordMeaningPopup);
        wordMeaningPopup.SetActive(false);
    }

    public void ShowWordMeaningPopup(System.Collections.Generic.List<WordData> words)
    {
        if (wordMeaningPopup == null || wordMeaningText == null || words == null || words.Count == 0) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        activeMeaningSpeakWord = words[0].word;
        var lines = new System.Collections.Generic.List<string>(words.Count);
        foreach (var wd in words)
            lines.Add($"<size=40><b>{wd.word.ToUpper()}</b></size>\n<color=#5E4632>{wd.meaning}</color>");
        wordMeaningText.text = string.Join("\n\n", lines);

        gameManager.SetBonusPopupOpen(true);
        wordMeaningPopup.transform.SetAsLastSibling();
        wordMeaningPopup.SetActive(true);
        Transform card = wordMeaningPopup.transform.Find("MeaningCard");
        StartCoroutine(PopupOpenRoutine(card != null ? card : wordMeaningPopup.transform));
        WordPronouncer.Speak(activeMeaningSpeakWord, forceEvenIfAutoOff: false);
    }

    public void HideWordMeaningPopup()
    {
        if (wordMeaningPopup == null || !wordMeaningPopup.activeSelf) return;
        WordPronouncer.Stop();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        wordMeaningPopup.SetActive(false);
        if (gameManager != null) gameManager.SetBonusPopupOpen(false);
    }

    void CreateCoinShopPopup()
    {
        if (canvas.transform.Find("CoinShopPopup") != null) return;
        coinShopPopup = CreatePopupOverlayWithBackdrop("CoinShopPopup", HideCoinShopPopup);

        Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
        GameObject card = UITheme.CreateImageObject("ShopCard", coinShopPopup.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform cr = card.GetComponent<RectTransform>();
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
        cr.sizeDelta = new Vector2(840f, 620f);
        UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.52f), new Vector2(0f, -14f));

        Sprite ribSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
        GameObject rib = UITheme.CreateImageObject("ShopRibbon", card.transform, ribSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rr = rib.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
        rr.pivot = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = new Vector2(0f, -6f);
        rr.sizeDelta = new Vector2(460f, 92f);
        TextMeshProUGUI rTxt = UITheme.CreateText("RibTxt", rib.transform, "NHẬN THÊM VÀNG", 36f, UITheme.WoodDark);
        UITheme.Stretch(rTxt.rectTransform, 6f);

        coinShopDescText = UITheme.CreateText("ShopDesc", card.transform, "", 29f, UITheme.WoodDark, FontStyles.Normal);
        RectTransform dr = coinShopDescText.rectTransform;
        dr.anchorMin = new Vector2(0f, 0.50f);
        dr.anchorMax = new Vector2(1f, 0.82f);
        dr.offsetMin = new Vector2(54f, 0f);
        dr.offsetMax = new Vector2(-54f, 0f);
        coinShopDescText.lineSpacing = 8f;

        Sprite emSp = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
        GameObject adObj = UITheme.CreateImageObject("WatchAdCoinsBtn", card.transform, emSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform ar = adObj.GetComponent<RectTransform>();
        ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 0.5f);
        ar.anchoredPosition = new Vector2(0f, -72f);
        ar.sizeDelta = new Vector2(590f, 106f);
        UITheme.AddShadow(adObj, new Color(0.04f, 0.20f, 0.10f, 0.42f), new Vector2(0f, -6f));

        coinShopAdBtn = adObj.AddComponent<Button>();
        coinShopAdBtn.targetGraphic = adObj.GetComponent<Image>();
        coinShopAdBtn.onClick.AddListener(() => gameManager.WatchAdForCoins());
        UITheme.AttachButtonJuice(adObj, 0.93f);

        Sprite adIc = UITheme.LoadProSprite("icon_ad_play");
        if (adIc != null)
        {
            GameObject ic = UITheme.CreateImageObject("AdIcon", adObj.transform, adIc, Color.white, sliced: false, raycastTarget: false);
            RectTransform ir = ic.GetComponent<RectTransform>();
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.anchoredPosition = new Vector2(54f, 0f);
            ir.sizeDelta = new Vector2(52f, 52f);
            ic.GetComponent<Image>().preserveAspect = true;
        }
        coinShopAdBtnText = UITheme.CreateText("AdTxt", adObj.transform, "XEM QUẢNG CÁO (+50 VÀNG)", 30f, Color.white);
        RectTransform atr = coinShopAdBtnText.rectTransform;
        atr.anchorMin = Vector2.zero;
        atr.anchorMax = Vector2.one;
        atr.offsetMin = new Vector2(72f, 6f);
        atr.offsetMax = new Vector2(-16f, -4f);

        CreatePopupPillButton(card.transform, "CloseShopBtn", "ĐÓNG", "btn_sky_pill", new Vector2(0f, -210f), new Vector2(320f, 84f), HideCoinShopPopup);
        coinShopPopup.SetActive(false);
    }

    public void ShowCoinShopPopup(int neededCoins)
    {
        if (coinShopPopup == null || gameManager == null) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        int remaining = AdRewardService.RemainingDailyAds();
        if (coinShopDescText != null)
        {
            string head = neededCoins > 0
                ? $"Bạn cần <b>{neededCoins} vàng</b> (hiện có {gameManager.CurrentCoins} vàng)."
                : $"Số dư hiện tại: <b>{gameManager.CurrentCoins} vàng</b>.";
            coinShopDescText.text = !AdRewardService.IsAvailable
                ? $"{head}\n\nKiếm vàng từ từ ẩn, vượt màn và quà ngày." : $"{head}\n\nMẹo: Tìm thêm từ phụ để kiếm +5 vàng mỗi từ, hoặc xem quảng cáo nhận ngay +50 vàng!\n<size=24><color=#6E6557>Còn {remaining}/{AdRewardService.MaxDailyAds} lượt nhận thưởng hôm nay</color></size>";
        }

        bool canAd = AdRewardService.CanWatchRewardedAd();
        if (coinShopAdBtn != null)
        {
            coinShopAdBtn.gameObject.SetActive(AdRewardService.IsAvailable);
            coinShopAdBtn.interactable = canAd;
        }
        if (coinShopAdBtnText != null)
            coinShopAdBtnText.text = canAd ? "XEM QUẢNG CÁO (+50 VÀNG)" : "HẾT LƯỢT HÔM NAY";

        gameManager.SetBonusPopupOpen(true);
        coinShopPopup.transform.SetAsLastSibling();
        coinShopPopup.SetActive(true);
        Transform card = coinShopPopup.transform.Find("ShopCard");
        StartCoroutine(PopupOpenRoutine(card != null ? card : coinShopPopup.transform));
    }

    public void HideCoinShopPopup()
    {
        if (coinShopPopup == null || !coinShopPopup.activeSelf) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        coinShopPopup.SetActive(false);
        if (gameManager != null) gameManager.SetBonusPopupOpen(false);
    }

    public bool CloseTopOpenPopup()
    {
        if (coinShopPopup != null && coinShopPopup.activeSelf)
        {
            HideCoinShopPopup();
            return true;
        }
        if (wordMeaningPopup != null && wordMeaningPopup.activeSelf)
        {
            HideWordMeaningPopup();
            return true;
        }
        if (bonusWordsPopup != null && bonusWordsPopup.activeSelf)
        {
            CloseBonusWordsPopup();
            return true;
        }
        return false;
    }

    public void ShowTimeUpPopup()
    {
        if (timeUpPopup == null) return;
        timeUpPopup.transform.SetAsLastSibling();
        timeUpPopup.SetActive(true);
        Transform card = timeUpPopup.transform.Find("TimeUpCard");
        StartCoroutine(PopupOpenRoutine(card != null ? card : timeUpPopup.transform));
    }

    public void HideTimeUpPopup()
    {
        if (timeUpPopup != null) timeUpPopup.SetActive(false);
    }

    void CreatePopupPillButton(Transform parent, string name, string label, string spriteName, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, bool darkText = false)
    {
        Sprite sp = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackRoundedSprite;
        GameObject obj = UITheme.CreateImageObject(name, parent, sp, Color.white, sliced: true, raycastTarget: true);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        UITheme.AddShadow(obj, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -6f));

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = obj.GetComponent<Image>();
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(obj, 0.93f);

        TextMeshProUGUI txt = UITheme.CreateText(name + "Txt", obj.transform, label, 30f, darkText ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(txt.rectTransform, 8f);
    }

    void CreateBonusJarAndPopup()
    {
        // 1. Nút Hũ Từ Ẩn nằm gọn bên trái phía trên nút Đảo chữ
        if (canvas.transform.Find("BonusJarButton") == null)
        {
            Sprite pillSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject jarObj = UITheme.CreateImageObject("BonusJarButton", canvas.transform, pillSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform jRect = jarObj.GetComponent<RectTransform>();
            SetBottomRect(jRect, new Vector2(0f, 0f), new Vector2(104f, 246f + safeBottomOffset), new Vector2(138f, 76f));
            UITheme.AddShadow(jarObj, new Color(0.10f, 0.05f, 0.02f, 0.45f), new Vector2(0f, -6f));

            Button jarBtn = jarObj.AddComponent<Button>();
            jarBtn.targetGraphic = jarObj.GetComponent<Image>();
            jarBtn.onClick.AddListener(OpenBonusWordsPopup);
            UITheme.AttachButtonJuice(jarObj, 0.90f);
            bonusJarTransform = jarObj.transform;

            Sprite starSp = UITheme.LoadProSprite("icon_star");
            if (starSp != null)
            {
                GameObject starIcon = UITheme.CreateImageObject("JarStar", jarObj.transform, starSp, Color.white, sliced: false, raycastTarget: false);
                RectTransform sRect = starIcon.GetComponent<RectTransform>();
                sRect.anchorMin = sRect.anchorMax = new Vector2(0f, 0.5f);
                sRect.pivot = new Vector2(0.5f, 0.5f);
                sRect.anchoredPosition = new Vector2(36f, 0f);
                sRect.sizeDelta = new Vector2(46f, 46f);
                starIcon.GetComponent<Image>().preserveAspect = true;
            }

            bonusJarCountText = UITheme.CreateText("JarCount", jarObj.transform, "0", 30f, UITheme.GoldSoft);
            RectTransform cRect = bonusJarCountText.rectTransform;
            cRect.anchorMin = new Vector2(0.45f, 0f);
            cRect.anchorMax = new Vector2(1f, 1f);
            cRect.offsetMin = new Vector2(0f, 4f);
            cRect.offsetMax = new Vector2(-12f, -4f);
        }

        // 2. Popup danh sách Từ Ẩn phong cách thẻ gỗ kem đồng nhất
        if (canvas.transform.Find("BonusWordsPopup") == null)
        {
            bonusWordsPopup = CreatePopupOverlayWithBackdrop("BonusWordsPopup", CloseBonusWordsPopup);

            Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
            GameObject card = UITheme.CreateImageObject("BonusCard", bonusWordsPopup.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(840f, 720f);
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.52f), new Vector2(0f, -14f));

            Sprite ribbonSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            GameObject ribbon = UITheme.CreateImageObject("BonusRibbon", card.transform, ribbonSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform rRect = ribbon.GetComponent<RectTransform>();
            rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 1f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(0f, -6f);
            rRect.sizeDelta = new Vector2(460f, 94f);
            UITheme.AddShadow(ribbon, new Color(0.18f, 0.08f, 0f, 0.40f), new Vector2(0f, -6f));

            TextMeshProUGUI rTxt = UITheme.CreateText("RibbonTxt", ribbon.transform, "HŨ TỪ ẨN", 40f, UITheme.WoodDark);
            UITheme.Stretch(rTxt.rectTransform, 8f);

            bonusWordsListText = UITheme.CreateText("BonusListText", card.transform, "", 32f, UITheme.WoodDark);
            RectTransform listRect = bonusWordsListText.rectTransform;
            listRect.anchorMin = new Vector2(0f, 0.24f);
            listRect.anchorMax = new Vector2(1f, 0.84f);
            listRect.offsetMin = new Vector2(54f, 10f);
            listRect.offsetMax = new Vector2(-54f, -10f);
            bonusWordsListText.lineSpacing = 10f;

            Sprite emSp = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject closeObj = UITheme.CreateImageObject("CloseBonusBtn", card.transform, emSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform clRect = closeObj.GetComponent<RectTransform>();
            clRect.anchorMin = clRect.anchorMax = new Vector2(0.5f, 0f);
            clRect.pivot = new Vector2(0.5f, 0.5f);
            clRect.anchoredPosition = new Vector2(0f, 96f);
            clRect.sizeDelta = new Vector2(360f, 96f);
            UITheme.AddShadow(closeObj, new Color(0.04f, 0.20f, 0.10f, 0.42f), new Vector2(0f, -6f));

            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.targetGraphic = closeObj.GetComponent<Image>();
            closeBtn.onClick.AddListener(CloseBonusWordsPopup);
            UITheme.AttachButtonJuice(closeObj, 0.92f);

            TextMeshProUGUI closeTxt = UITheme.CreateText("CloseTxt", closeObj.transform, "ĐÓNG", 34f, Color.white);
            UITheme.Stretch(closeTxt.rectTransform, 8f);
            UITheme.AddShadow(closeTxt.gameObject, new Color(0.04f, 0.22f, 0.10f, 0.80f), new Vector2(2f, -2f));

            bonusWordsPopup.SetActive(false);
        }
    }

    public void UpdateBonusJar(int count, bool pulse = true)
    {
        if (bonusJarCountText != null)
            bonusJarCountText.text = count.ToString();
        if (pulse && bonusJarTransform != null && gameObject.activeInHierarchy)
            StartCoroutine(PulseJarRoutine(bonusJarTransform));
    }

    IEnumerator PulseJarRoutine(Transform target)
    {
        float duration = 0.26f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (target == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            float scale = 1f + 0.20f * Mathf.Sin(p * Mathf.PI);
            target.localScale = Vector3.one * scale;
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    void OpenBonusWordsPopup()
    {
        if (gameManager == null || !gameManager.CanInteract || bonusWordsPopup == null) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        var words = gameManager.FoundBonusWords;
        if (bonusWordsListText != null)
        {
            if (words == null || words.Count == 0)
            {
                bonusWordsListText.text = "Chưa tìm thấy từ ẩn nào trong màn này.\n\n<size=28><color=#7A4A2A>Mẹo: Ghép các từ tiếng Anh hợp lệ không nằm trên bảng ô chữ để nhận ngay +5 vàng mỗi từ!</color></size>";
            }
            else
            {
                System.Collections.Generic.List<string> sorted = new System.Collections.Generic.List<string>(words);
                sorted.Sort();
                bonusWordsListText.text = $"Đã khám phá {sorted.Count} từ ẩn (+{sorted.Count * gameManager.bonusCoinReward} vàng):\n\n<color=#B86B00>{string.Join("   •   ", sorted)}</color>";
            }
        }

        gameManager.SetBonusPopupOpen(true);
        bonusWordsPopup.transform.SetAsLastSibling();
        bonusWordsPopup.SetActive(true);
        Transform card = bonusWordsPopup.transform.Find("BonusCard");
        StartCoroutine(PopupOpenRoutine(card != null ? card : bonusWordsPopup.transform));
    }

    void CloseBonusWordsPopup()
    {
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        if (bonusWordsPopup != null) bonusWordsPopup.SetActive(false);
        if (gameManager != null) gameManager.SetBonusPopupOpen(false);
    }

    private CanvasGroup wordToastGroup;
    private TextMeshProUGUI wordToastLabel;
    private GameObject toastSpeaker;
    private GameObject winSpeaker;
    private string toastWord;
    private string winWord;

    public void ResetWordFeedback()
    {
        SetToastWord(null);
        if (wordToastGroup != null) wordToastGroup.alpha = 0f;
    }

    public void SetToastWord(string word)
    {
        toastWord = word;
        if (toastSpeaker == null) return;
        bool hasWord = !string.IsNullOrEmpty(word);
        toastSpeaker.SetActive(hasWord);
        wordToastGroup.blocksRaycasts = hasWord;
        wordToastGroup.interactable = hasWord;
        wordToastLabel.rectTransform.offsetMax = new Vector2(hasWord ? -186f : -18f, -18f);
    }

    void CreateToast()
    {
        if (canvas.transform.Find("GameplayToast") != null) return;

        Sprite toastSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject toast = UITheme.CreateImageObject("GameplayToast", canvas.transform, toastSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rect = toast.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 60f);
        rect.sizeDelta = new Vector2(760f, 92f);
        UITheme.AddShadow(toast, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -6f));

        CanvasGroup group = toast.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        TextMeshProUGUI label = UITheme.CreateText("ToastText", toast.transform, "", 31f, Color.white);
        UITheme.Stretch(label.rectTransform, 18f);
        UITheme.AddShadow(label.gameObject, new Color(0f, 0f, 0f, 0.78f), new Vector2(2f, -2f));
        wordToastGroup = group;
        wordToastLabel = label;
        CreatePopupPillButton(toast.transform, "ToastSpeaker", "NGHE", "btn_sky_pill",
            new Vector2(288f, 0f), new Vector2(146f, 70f), () => WordPronouncer.Speak(toastWord));
        toastSpeaker = toast.transform.Find("ToastSpeaker").gameObject;
        SetToastWord(null);
        gameManager.RegisterToast(label, group);
    }

    void PolishPausePanel()
    {
        if (gameManager.pausePanel == null) return;

        Transform pauseRoot = gameManager.pausePanel.transform;
        CanvasScaler strayScaler = gameManager.pausePanel.GetComponent<CanvasScaler>();
        if (strayScaler != null) strayScaler.enabled = false;

        Transform dimImg = pauseRoot.Find("Image");
        if (dimImg != null)
        {
            Image dim = dimImg.GetComponent<Image>();
            if (dim != null) dim.color = UITheme.BackdropDim;
            dimImg.SetAsFirstSibling();
        }

        RectTransform card = pauseRoot.Find("BackgroudPause") as RectTransform;
        if (card == null) return;

        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = new Vector2(880f, 840f);
        card.localScale = Vector3.one;

        Image cardImg = card.GetComponent<Image>();
        if (cardImg != null)
        {
            Sprite cardSp = UITheme.LoadProSprite("panel_cute_card");
            if (cardSp != null)
            {
                cardImg.sprite = cardSp;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;
            }
        }
        UITheme.AddShadow(card.gameObject, new Color(0f, 0f, 0f, 0.48f), new Vector2(0f, -14f));

        TextMeshProUGUI pauseTitle = null;
        foreach (Transform child in pauseRoot)
        {
            TextMeshProUGUI tmp = child.GetComponent<TextMeshProUGUI>();
            if (tmp != null) { pauseTitle = tmp; break; }
        }

        if (card.Find("PauseHeaderRibbon") == null)
        {
            Sprite ribbonSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            GameObject ribbon = UITheme.CreateImageObject("PauseHeaderRibbon", card, ribbonSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform rRect = ribbon.GetComponent<RectTransform>();
            rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 1f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(0f, -8f);
            rRect.sizeDelta = new Vector2(460f, 96f);
            UITheme.AddShadow(ribbon, new Color(0.15f, 0.08f, 0.02f, 0.42f), new Vector2(0f, -6f));

            if (pauseTitle != null)
            {
                pauseTitle.transform.SetParent(ribbon.transform, false);
                UITheme.ApplyCleanFont(pauseTitle);
                UITheme.Stretch(pauseTitle.rectTransform, 8f);
                pauseTitle.text = "TẠM DỪNG";
                pauseTitle.fontSize = 42f;
                pauseTitle.fontStyle = FontStyles.Bold;
                pauseTitle.color = UITheme.WoodDark;
                pauseTitle.alignment = TextAlignmentOptions.Center;
            }
        }

        // Lưới 2x2 chuẩn vuông dùng toàn bộ icon ProUI đồng nhất (không lẫn icon mặt cười/pixel!)
        StylePauseGridButton(card, "BGMButton", new Vector2(-190f, 145f), "Nhạc nền", "btn_circle_music_on");
        StylePauseGridButton(card, "SoundButton", new Vector2(190f, 145f), "Âm thanh", "icon_sfx_on");
        StylePauseGridButton(card, "HomeButton", new Vector2(-190f, -110f), "Trang chủ", "btn_circle_home");
        StylePauseGridButton(card, "ResumeButton", new Vector2(190f, -110f), "Tiếp tục", "btn_circle_play");

        if (card.Find("PauseMapButton") == null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            const bool showAdminWin = true;
#else
            const bool showAdminWin = false;
#endif
            Sprite skySp = UITheme.LoadProSprite("btn_sky_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject mapBtnObj = UITheme.CreateImageObject("PauseMapButton", card, skySp, Color.white, sliced: true, raycastTarget: true);
            RectTransform mRect = mapBtnObj.GetComponent<RectTransform>();
            mRect.anchorMin = mRect.anchorMax = new Vector2(0.5f, 0f);
            mRect.pivot = new Vector2(0.5f, 0.5f);
            mRect.anchoredPosition = new Vector2(showAdminWin ? -195f : 0f, 96f);
            mRect.sizeDelta = new Vector2(showAdminWin ? 360f : 460f, 90f);
            UITheme.AddShadow(mapBtnObj, new Color(0f, 0.14f, 0.28f, 0.38f), new Vector2(0f, -6f));

            Button mapBtn = mapBtnObj.AddComponent<Button>();
            mapBtn.targetGraphic = mapBtnObj.GetComponent<Image>();
            mapBtn.onClick.AddListener(gameManager.GoToLevelSelection);
            UITheme.AttachButtonJuice(mapBtnObj, 0.93f);

            TextMeshProUGUI mapTxt = UITheme.CreateText("MapTxt", mapBtnObj.transform, "BẢN ĐỒ MÀN CHƠI", showAdminWin ? 26f : 30f, Color.white);
            mapTxt.textWrappingMode = TextWrappingModes.NoWrap;
            UITheme.Stretch(mapTxt.rectTransform, 10f);
            UITheme.AddShadow(mapTxt.gameObject, new Color(0f, 0.16f, 0.32f, 0.78f), new Vector2(2f, -2f));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            {
                Sprite goldSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
                GameObject winBtnObj = UITheme.CreateImageObject("AdminQuickWinButton", card, goldSp, Color.white, sliced: true, raycastTarget: true);
                RectTransform wRect = winBtnObj.GetComponent<RectTransform>();
                wRect.anchorMin = wRect.anchorMax = new Vector2(0.5f, 0f);
                wRect.pivot = new Vector2(0.5f, 0.5f);
                wRect.anchoredPosition = new Vector2(195f, 96f);
                wRect.sizeDelta = new Vector2(360f, 90f);
                UITheme.AddShadow(winBtnObj, new Color(0.20f, 0.10f, 0.02f, 0.38f), new Vector2(0f, -6f));

                Button winBtn = winBtnObj.AddComponent<Button>();
                winBtn.targetGraphic = winBtnObj.GetComponent<Image>();
                winBtn.onClick.AddListener(gameManager.AdminQuickWinLevel);
                UITheme.AttachButtonJuice(winBtnObj, 0.93f);

                TextMeshProUGUI winTxt = UITheme.CreateText("WinTxt", winBtnObj.transform, "ADMIN: QUA MÀN", 26f, UITheme.WoodDark);
                winTxt.textWrappingMode = TextWrappingModes.NoWrap;
                UITheme.Stretch(winTxt.rectTransform, 10f);
            }
#endif
        }
    }

    void StylePauseGridButton(Transform card, string childName, Vector2 pos, string caption, string proSpriteName)
    {
        RectTransform rect = card.Find(childName) as RectTransform;
        if (rect == null) return;

        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(158f, 158f);
        rect.localScale = Vector3.one;

        Image img = rect.GetComponent<Image>();
        if (img != null)
        {
            Sprite sp = UITheme.LoadProSprite(proSpriteName);
            if (sp != null) img.sprite = sp;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        UITheme.AddShadow(rect.gameObject, new Color(0.14f, 0.07f, 0.02f, 0.36f), new Vector2(0f, -6f));
        UITheme.AttachButtonJuice(rect.gameObject, 0.90f);

        TextMeshProUGUI label = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            UITheme.ApplyCleanFont(label);
            RectTransform lRect = label.rectTransform;
            lRect.anchorMin = lRect.anchorMax = new Vector2(0.5f, 0f);
            lRect.pivot = new Vector2(0.5f, 1f);
            lRect.anchoredPosition = new Vector2(0f, -6f);
            lRect.sizeDelta = new Vector2(280f, 46f);
            label.text = caption;
            label.fontSize = 30f;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = UITheme.WoodDark;
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    void PolishWinPanel()
    {
        if (gameManager.winPanel == null) return;

        Transform winRoot = gameManager.winPanel.transform;
        Image rootImg = gameManager.winPanel.GetComponent<Image>();
        if (rootImg != null)
        {
            rootImg.sprite = null;
            rootImg.color = UITheme.BackdropDim;
        }

        RectTransform cardRect = winRoot.Find("WinCard") as RectTransform;
        if (cardRect == null)
        {
            Sprite cuteCard = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
            GameObject cardObj = UITheme.CreateImageObject(
                "WinCard",
                winRoot,
                cuteCard,
                Color.white,
                sliced: true,
                raycastTarget: false
            );
            cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(900f, 1080f);
            UITheme.AddShadow(cardObj, new Color(0f, 0f, 0f, 0.50f), new Vector2(0f, -16f));

            // Dải ruy-băng vàng "CHIẾN THẮNG!"
            Sprite ribbonSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            GameObject ribbon = UITheme.CreateImageObject("WinRibbon", cardRect, ribbonSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform rRect = ribbon.GetComponent<RectTransform>();
            rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 1f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(0f, -6f);
            rRect.sizeDelta = new Vector2(520f, 98f);
            UITheme.AddShadow(ribbon, new Color(0.18f, 0.08f, 0f, 0.42f), new Vector2(0f, -6f));

            TextMeshProUGUI ribbonTxt = UITheme.CreateText("WinRibbonText", ribbon.transform, "CHIẾN THẮNG!", 42f, UITheme.WoodDark);
            UITheme.Stretch(ribbonTxt.rectTransform, 8f);

            // 3 ngôi sao vàng/xám thể hiện đánh giá 1-3 sao
            Sprite starSp = UITheme.LoadProSprite("icon_star");
            Vector2[] starPos = { new Vector2(-130f, 376f), new Vector2(0f, 404f), new Vector2(130f, 376f) };
            float[] starSizes = { 92f, 118f, 92f };
            float[] starRots = { 14f, 0f, -14f };
            for (int i = 0; i < 3; i++)
            {
                GameObject st = UITheme.CreateImageObject($"WinStar_{i}", cardRect, starSp, Color.white, sliced: false, raycastTarget: false);
                RectTransform stRect = st.GetComponent<RectTransform>();
                stRect.anchorMin = stRect.anchorMax = new Vector2(0.5f, 0.5f);
                stRect.anchoredPosition = starPos[i];
                stRect.sizeDelta = Vector2.one * starSizes[i];
                stRect.localRotation = Quaternion.Euler(0f, 0f, starRots[i]);
                Image stImg = st.GetComponent<Image>();
                stImg.preserveAspect = true;
                winStarImages[i] = stImg;
                UITheme.AddShadow(st, new Color(0.35f, 0.18f, 0f, 0.35f), new Vector2(0f, -6f));
            }

            // Dòng tổng kết chi tiết & khung Sổ tay Từ vựng thu gọn
            winSummaryText = UITheme.CreateText("WinSummaryText", cardRect, "", 27f, UITheme.TextMuted, FontStyles.Bold);
            RectTransform sumRect = winSummaryText.rectTransform;
            sumRect.anchorMin = sumRect.anchorMax = new Vector2(0.5f, 0.5f);
            sumRect.anchoredPosition = new Vector2(0f, 94f);
            sumRect.sizeDelta = new Vector2(760f, 52f);

            GameObject recapBox = UITheme.CreateImageObject("WinVocabBox", cardRect, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.82f), sliced: true, raycastTarget: false);
            RectTransform vbRect = recapBox.GetComponent<RectTransform>();
            vbRect.anchorMin = vbRect.anchorMax = new Vector2(0.5f, 0.5f);
            vbRect.anchoredPosition = new Vector2(0f, -24f);
            vbRect.sizeDelta = new Vector2(760f, 154f);

            winVocabRecapText = UITheme.CreateText("WinVocabRecapText", recapBox.transform, "", 24f, UITheme.WoodDark, FontStyles.Normal);
            UITheme.Stretch(winVocabRecapText.rectTransform, 14f);
            winVocabRecapText.lineSpacing = 4f;
            winVocabRecapText.enableAutoSizing = true;
            winVocabRecapText.fontSizeMin = 18f;
            winVocabRecapText.fontSizeMax = 24f;
            CreatePopupPillButton(recapBox.transform, "WinSpeaker", "NGHE", "btn_sky_pill",
                new Vector2(288f, 0f), new Vector2(146f, 70f), () => WordPronouncer.Speak(winWord));
            winSpeaker = recapBox.transform.Find("WinSpeaker").gameObject;
            winSpeaker.SetActive(false);
        }

        if (gameManager.winText != null)
        {
            gameManager.winText.transform.SetParent(cardRect, false);
            UITheme.ApplyCleanFont(gameManager.winText);
            RectTransform wtRect = gameManager.winText.rectTransform;
            wtRect.anchorMin = wtRect.anchorMax = new Vector2(0.5f, 0.5f);
            wtRect.pivot = new Vector2(0.5f, 0.5f);
            wtRect.anchoredPosition = new Vector2(0f, 206f);
            wtRect.sizeDelta = new Vector2(760f, 144f);
            gameManager.winText.enableAutoSizing = true;
            gameManager.winText.fontSizeMin = 28f;
            gameManager.winText.fontSizeMax = 39f;
            gameManager.winText.lineSpacing = 6f;
            gameManager.winText.fontStyle = FontStyles.Bold;
            gameManager.winText.alignment = TextAlignmentOptions.Center;
            gameManager.winText.color = UITheme.WoodDark;
        }

        if (gameManager.nextLevelButton != null)
        {
            gameManager.nextLevelButton.transform.SetParent(cardRect, false);
            RectTransform nextRect = gameManager.nextLevelButton.GetComponent<RectTransform>();
            nextRect.anchorMin = nextRect.anchorMax = new Vector2(0.5f, 0.5f);
            nextRect.pivot = new Vector2(0.5f, 0.5f);
            nextRect.anchoredPosition = new Vector2(0f, -182f);
            nextRect.sizeDelta = new Vector2(560f, 102f);
            nextRect.localScale = Vector3.one;

            Image nextImg = gameManager.nextLevelButton.GetComponent<Image>();
            if (nextImg != null)
            {
                nextImg.sprite = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
                nextImg.type = Image.Type.Sliced;
                nextImg.color = Color.white;
            }
            UITheme.AddShadow(gameManager.nextLevelButton.gameObject, new Color(0.05f, 0.20f, 0.10f, 0.45f), new Vector2(0f, -8f));
            UITheme.AttachButtonJuice(gameManager.nextLevelButton.gameObject, 0.93f);

            TextMeshProUGUI nextTxt = gameManager.nextLevelButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (nextTxt != null)
            {
                UITheme.ApplyCleanFont(nextTxt);
                UITheme.Stretch(nextTxt.rectTransform, 12f);
                nextTxt.fontSize = 36f;
                nextTxt.fontStyle = FontStyles.Bold;
                nextTxt.color = Color.white;
                UITheme.AddShadow(nextTxt.gameObject, new Color(0.04f, 0.22f, 0.10f, 0.80f), new Vector2(2f, -3f));
            }
        }

        if (cardRect.Find("WinDoubleRewardBtn") == null)
        {
            Sprite goldSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            winDoubleBtnObj = UITheme.CreateImageObject("WinDoubleRewardBtn", cardRect, goldSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform dr = winDoubleBtnObj.GetComponent<RectTransform>();
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
            dr.anchoredPosition = new Vector2(0f, -304f);
            dr.sizeDelta = new Vector2(520f, 88f);
            UITheme.AddShadow(winDoubleBtnObj, new Color(0.18f, 0.10f, 0.02f, 0.36f), new Vector2(0f, -6f));

            winDoubleBtn = winDoubleBtnObj.AddComponent<Button>();
            winDoubleBtn.targetGraphic = winDoubleBtnObj.GetComponent<Image>();
            winDoubleBtn.onClick.AddListener(gameManager.ClaimDoubleWinReward);
            UITheme.AttachButtonJuice(winDoubleBtnObj, 0.93f);

            Sprite adIc = UITheme.LoadProSprite("icon_ad_play");
            if (adIc != null)
            {
                GameObject ic = UITheme.CreateImageObject("AdIcon", winDoubleBtnObj.transform, adIc, Color.white, sliced: false, raycastTarget: false);
                RectTransform ir = ic.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(46f, 0f);
                ir.sizeDelta = new Vector2(46f, 46f);
                ic.GetComponent<Image>().preserveAspect = true;
            }
            winDoubleBtnText = UITheme.CreateText("DoubleTxt", winDoubleBtnObj.transform, "NHẬN X2 VÀNG (QC)", 28f, UITheme.WoodDark);
            RectTransform dtr = winDoubleBtnText.rectTransform;
            dtr.anchorMin = Vector2.zero;
            dtr.anchorMax = Vector2.one;
            dtr.offsetMin = new Vector2(64f, 4f);
            dtr.offsetMax = new Vector2(-14f, -2f);
        }

        if (cardRect.Find("WinMapButton") == null)
        {
            Sprite skySp = UITheme.LoadProSprite("btn_sky_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject mapBtnObj = UITheme.CreateImageObject("WinMapButton", cardRect, skySp, Color.white, sliced: true, raycastTarget: true);
            RectTransform mapRect = mapBtnObj.GetComponent<RectTransform>();
            mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0.5f);
            mapRect.pivot = new Vector2(0.5f, 0.5f);
            mapRect.anchoredPosition = new Vector2(142f, -418f);
            mapRect.sizeDelta = new Vector2(268f, 84f);
            UITheme.AddShadow(mapBtnObj, new Color(0.04f, 0.16f, 0.28f, 0.38f), new Vector2(0f, -6f));

            Button mapButton = mapBtnObj.AddComponent<Button>();
            mapButton.targetGraphic = mapBtnObj.GetComponent<Image>();
            mapButton.onClick.AddListener(gameManager.GoToLevelSelection);
            UITheme.AttachButtonJuice(mapBtnObj, 0.93f);

            TextMeshProUGUI mapLabel = UITheme.CreateText("MapButtonText", mapBtnObj.transform, "BẢN ĐỒ", 29f, Color.white);
            UITheme.Stretch(mapLabel.rectTransform, 8f);
            UITheme.AddShadow(mapLabel.gameObject, new Color(0f, 0.16f, 0.32f, 0.78f), new Vector2(2f, -2f));

            // Nút Chơi lại nhỏ gọn bên trái nút Bản đồ
            CreatePopupPillButton(cardRect, "WinReplayButton", "CHƠI LẠI", "btn_gold_ribbon", new Vector2(-142f, -418f), new Vector2(268f, 84f), () => gameManager.ReplayCurrentLevel(), darkText: true);
        }
    }

    public void MarkDoubleRewardClaimed(int bonus)
    {
        if (winDoubleBtn != null) winDoubleBtn.interactable = false;
        if (winDoubleBtnText != null) winDoubleBtnText.text = $"ĐÃ NHẬN +{bonus} VÀNG";
    }

    public void UpdateWinPanelDetails(
        int earnedStars,
        int baseAndDailyCoins,
        int bonusWordCount,
        int extraCoins,
        System.Collections.Generic.List<WordData> words,
        bool isDailyChallengeBonus,
        string solvedWord)
    {
        winWord = solvedWord;
        if (winSpeaker != null)
        {
            bool hasWord = !string.IsNullOrEmpty(solvedWord);
            winSpeaker.SetActive(hasWord);
            winVocabRecapText.rectTransform.offsetMax = new Vector2(hasWord ? -170f : -14f, -14f);
        }
        if (winDoubleBtnObj != null)
        {
            bool canDouble = AdRewardService.CanWatchRewardedAd() && baseAndDailyCoins > 0;
            winDoubleBtnObj.SetActive(AdRewardService.IsAvailable && baseAndDailyCoins > 0);
            if (winDoubleBtn != null) winDoubleBtn.interactable = canDouble;
            if (winDoubleBtnText != null)
                winDoubleBtnText.text = canDouble ? $"NHẬN X2 (+{baseAndDailyCoins} VÀNG)" : "HẾT LƯỢT X2 HÔM NAY";
        }
        Sprite fullStar = UITheme.LoadProSprite("icon_star");
        Sprite emptyStar = UITheme.LoadProSprite("icon_star_empty") ?? fullStar;
        for (int i = 0; i < 3; i++)
        {
            if (winStarImages[i] == null) continue;
            bool earned = i < earnedStars;
            winStarImages[i].sprite = earned ? fullStar : emptyStar;
            winStarImages[i].color = Color.white;
        }
        GameVFX.AnimateWinStars(this, winStarImages, earnedStars);

        if (winSummaryText != null)
        {
            var parts = new System.Collections.Generic.List<string>();
            parts.Add($"Đánh giá: {earnedStars}/3 sao");
            if (bonusWordCount > 0) parts.Add($"Từ ẩn: {bonusWordCount}");
            if (extraCoins > 0) parts.Add($"Thưởng thêm: +{extraCoins} vàng");
            winSummaryText.text = string.Join("  •  ", parts);
        }

        if (winVocabRecapText != null)
        {
            if (words != null && words.Count > 0)
            {
                var lines = new System.Collections.Generic.List<string>();
                int limit = Mathf.Min(4, words.Count);
                WordData solved = words.Find(word => string.Equals(word.word, solvedWord, System.StringComparison.OrdinalIgnoreCase));
                if (solved != null) lines.Add($"<b>{solved.word}</b>: {solved.meaning}");
                foreach (WordData word in words)
                {
                    if (lines.Count >= limit) break;
                    if (word != solved) lines.Add($"<b>{word.word}</b>: {word.meaning}");
                }
                winVocabRecapText.text = "<b>SỔ TỪ VỰNG ĐÃ LƯU</b>\n" + string.Join("   |   ", lines);
            }
            else
            {
                winVocabRecapText.text = isDailyChallengeBonus ? "Bạn đã hoàn thành thử thách hôm nay!" : "";
            }
        }
    }

    public void UpdateProgress(int found, int total, bool animate = true)
    {
        if (progressFillImage == null) return;
        float target = total > 0 ? Mathf.Clamp01((float)found / total) : 0f;
        if (!animate || !gameObject.activeInHierarchy)
        {
            progressFillImage.fillAmount = target;
            return;
        }
        if (progressRoutine != null) StopCoroutine(progressRoutine);
        progressRoutine = StartCoroutine(AnimateProgressFill(target));
    }

    IEnumerator AnimateProgressFill(float target)
    {
        float start = progressFillImage.fillAmount;
        float elapsed = 0f;
        float duration = 0.28f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            progressFillImage.fillAmount = Mathf.Lerp(start, target, t);
            yield return null;
        }
        progressFillImage.fillAmount = target;
        progressRoutine = null;
    }

    public void AnimatePopupOpen(GameObject panel)
    {
        if (panel == null || !gameObject.activeInHierarchy) return;
        Transform card = panel.transform.Find("WinCard");
        if (card == null) card = panel.transform.Find("BackgroudPause");
        StartCoroutine(PopupOpenRoutine(card != null ? card : panel.transform));
    }

    IEnumerator PopupOpenRoutine(Transform target)
    {
        if (target == null) yield break;
        float duration = 0.24f;
        float elapsed = 0f;
        target.localScale = Vector3.one * 0.80f;
        while (elapsed < duration)
        {
            if (target == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = t < 0.70f
                ? Mathf.Lerp(0.80f, 1.06f, t / 0.70f)
                : Mathf.Lerp(1.06f, 1f, (t - 0.70f) / 0.30f);
            target.localScale = Vector3.one * scale;
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    RectTransform FindRect(string objectName)
    {
        foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true))
            if (child.name == objectName) return child as RectTransform;
        return null;
    }

    static void SetBottomRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
