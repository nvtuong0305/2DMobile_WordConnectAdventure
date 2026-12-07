using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    public CanvasGroup fadeGroup;
    public float fadeDuration = 0.5f;

    [Header("UI Panels")]
    public GameObject resetConfirmPopup;

    private Canvas mainCanvas;
    private GameObject resetBackdrop;
    private TextMeshProUGUI statsText;
    private TextMeshProUGUI statsStarText;
    private TextMeshProUGUI footerWorldText;
    private TextMeshProUGUI playButtonLabel;
    private Image bgmToggleImg;
    private Image sfxToggleImg;
    private Image pronounceToggleImg;
    private Image hapticToggleImg;
    private CanvasGroup menuToastGroup;
    private TextMeshProUGUI menuToastText;
    private Coroutine toastRoutine;
    private bool menuInitialized;
    private readonly List<RectTransform> logoTileRects = new List<RectTransform>();
    private readonly List<Vector2> logoTileBasePos = new List<Vector2>();
    private GameObject activeHubModal;
    private bool changingScene;
    private bool isSpinningWheel;
    private RectTransform statsCoinIconRect;

    void Awake()
    {
        Time.timeScale = 1f;
        PolishMenu();

        if (resetConfirmPopup != null)
            resetConfirmPopup.SetActive(false);
        if (resetBackdrop != null)
            resetBackdrop.SetActive(false);
    }

    void Start()
    {
        if (SoundManager.instance != null)
            SoundManager.instance.PlayBgmTrack(SoundManager.BgmTrack.Menu);
        WordPronouncer.WarmUp();
        RefreshAudioButtons();
        RefreshPlayerInfo();
    }

    void PolishMenu()
    {
        if (menuInitialized) return;
        mainCanvas = UITheme.FindRootCanvas(this);
        if (mainCanvas == null) return;
        menuInitialized = true;

        UITheme.NormalizeCanvasScaler(mainCanvas);

        // 1. Nền tranh minh họa Cozy Storybook đồng nhất toàn game
        Transform bgTransform = mainCanvas.transform.Find("Background");
        if (bgTransform != null)
        {
            Image bgImg = bgTransform.GetComponent<Image>();
            Sprite menuBg = UITheme.LoadProSprite("bg_mainmenu");
            if (bgImg != null && menuBg != null)
            {
                bgImg.sprite = menuBg;
                bgImg.color = Color.white;
                bgImg.preserveAspect = false;
            }

            if (mainCanvas.transform.Find("MenuVignette") == null)
            {
                GameObject vignette = UITheme.CreateImageObject("MenuVignette", mainCanvas.transform, UITheme.VignetteSprite, Color.white, sliced: false, raycastTarget: false);
                UITheme.Stretch(vignette.GetComponent<RectTransform>());
                vignette.transform.SetSiblingIndex(bgTransform.GetSiblingIndex() + 1);
            }
        }

        AmbientEffectUI.Attach(mainCanvas.transform, AmbientEffectUI.Theme.MainMenuPetals);

        // 2. Logo ô chữ 3D nổi bật "N Ố I   C H Ữ" + ruy-băng "PHIÊU LƯU TỪ VỰNG" bay nhẹ trên bầu trời
        CreateWordTileLogo();

        // 3. Bộ nút hành động đặt gọn ở 1/3 dưới màn hình để lộ trọn khung cảnh đồng cỏ & ngôi nhà ở giữa
        float bottomOffset = UITheme.GetSafeBottomOffset(mainCanvas);

        playButtonLabel = StyleMenuButtonWithIcon(
            "PlayButton",
            new Vector2(0f, 248f + bottomOffset),
            new Vector2(680f, 146f),
            "btn_hero_play",
            "icon_play_inline",
            "BẮT ĐẦU",
            44f,
            Color.white,
            Color.white,
            iconSize: 48f,
            isPrimary: true
        );

        Transform oldReset = mainCanvas.transform.Find("ResetButton");
        if (oldReset != null) oldReset.gameObject.SetActive(false);
        Transform oldQuit = mainCanvas.transform.Find("QuitButton");
        if (oldQuit != null) oldQuit.gameObject.SetActive(false);

        CreateTopHudBar();
        CreateFeatureHubDock(bottomOffset);
        CreateFooterWorldPill(bottomOffset);
        PolishResetConfirmPopup();
        CreateMenuToast();
        RefreshPlayerInfo();

        if (fadeGroup != null)
            fadeGroup.transform.SetAsLastSibling();
    }

    void CreateWordTileLogo()
    {
        if (mainCanvas.transform.Find("WordTileLogoGroup") != null) return;

        float topOffset = UITheme.GetSafeTopOffset(mainCanvas);
        Sprite tileSp = UITheme.LoadProSprite("tile_logo_gold") ?? UITheme.LoadProSprite("tile_revealed") ?? UITheme.FallbackRoundedSprite;
        Sprite ribbonSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
        Sprite starSp = UITheme.LoadProSprite("icon_star");

        GameObject group = new GameObject("WordTileLogoGroup", typeof(RectTransform));
        group.layer = mainCanvas.gameObject.layer;
        group.transform.SetParent(mainCanvas.transform, false);
        RectTransform gRect = group.GetComponent<RectTransform>();
        gRect.anchorMin = gRect.anchorMax = new Vector2(0.5f, 1f);
        gRect.pivot = new Vector2(0.5f, 0.5f);
        gRect.anchoredPosition = new Vector2(0f, -325f - topOffset);
        gRect.sizeDelta = new Vector2(960f, 300f);

        // 3 ngôi sao vàng tỏa sáng phía trên logo ô chữ
        if (starSp != null)
        {
            Vector2[] starPos = { new Vector2(-120f, 102f), new Vector2(0f, 124f), new Vector2(120f, 102f) };
            float[] starSizes = { 66f, 88f, 66f };
            float[] starRots = { 16f, 0f, -16f };
            for (int i = 0; i < 3; i++)
            {
                GameObject st = UITheme.CreateImageObject($"LogoStar_{i}", group.transform, starSp, Color.white, sliced: false, raycastTarget: false);
                RectTransform sr = st.GetComponent<RectTransform>();
                sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
                sr.anchoredPosition = starPos[i];
                sr.sizeDelta = Vector2.one * starSizes[i];
                sr.localRotation = Quaternion.Euler(0f, 0f, starRots[i]);
                st.GetComponent<Image>().preserveAspect = true;
                UITheme.AddShadow(st, new Color(0.42f, 0.22f, 0.02f, 0.36f), new Vector2(0f, -6f));
            }
        }

        // Hàng 6 ô chữ gỗ 3D: "N Ố I"  +  "C H Ữ" xoay nghiêng tinh nghịch, nhấp nhô nhẹ
        string[] letters = { "N", "Ố", "I", "C", "H", "Ữ" };
        float[] posX = { -355f, -225f, -95f, 95f, 225f, 355f };
        float[] posY = { 8f, 22f, 12f, 12f, 22f, 8f };
        float[] tilts = { 6f, -3.5f, 4f, -4f, 3.5f, -6f };

        logoTileRects.Clear();
        logoTileBasePos.Clear();

        for (int i = 0; i < letters.Length; i++)
        {
            GameObject tileObj = UITheme.CreateImageObject($"LogoTile_{i}", group.transform, tileSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform tRect = tileObj.GetComponent<RectTransform>();
            tRect.anchorMin = tRect.anchorMax = new Vector2(0.5f, 0.5f);
            tRect.anchoredPosition = new Vector2(posX[i], posY[i]);
            tRect.sizeDelta = new Vector2(124f, 124f);
            tRect.localRotation = Quaternion.Euler(0f, 0f, tilts[i]);
            UITheme.AddShadow(tileObj, new Color(0.24f, 0.12f, 0.02f, 0.48f), new Vector2(0f, -10f));

            TextMeshProUGUI letterTxt = UITheme.CreateText($"Letter_{i}", tileObj.transform, letters[i], 68f, UITheme.WoodDark);
            RectTransform lr = letterTxt.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(6f, 10f);
            lr.offsetMax = new Vector2(-6f, -4f);
            UITheme.AddShadow(letterTxt.gameObject, new Color(1f, 0.96f, 0.80f, 0.72f), new Vector2(0f, -3f));

            logoTileRects.Add(tRect);
            logoTileBasePos.Add(tRect.anchoredPosition);
        }

        // Dải ruy-băng vàng gỗ tinh tế ngay dưới hàng ô chữ
        GameObject ribbon = UITheme.CreateImageObject("LogoSubtitleRibbon", group.transform, ribbonSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rRect = ribbon.GetComponent<RectTransform>();
        rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 0.5f);
        rRect.anchoredPosition = new Vector2(0f, -92f);
        rRect.sizeDelta = new Vector2(650f, 82f);
        UITheme.AddShadow(ribbon, new Color(0.20f, 0.10f, 0.02f, 0.44f), new Vector2(0f, -8f));

        TextMeshProUGUI subTxt = UITheme.CreateText("SubTitleText", ribbon.transform, "PHIÊU LƯU TỪ VỰNG", 34f, UITheme.WoodDark);
        subTxt.characterSpacing = 6f;
        RectTransform srRect = subTxt.rectTransform;
        srRect.anchorMin = Vector2.zero;
        srRect.anchorMax = Vector2.one;
        srRect.offsetMin = new Vector2(20f, 8f);
        srRect.offsetMax = new Vector2(-20f, -4f);
        UITheme.AddShadow(subTxt.gameObject, new Color(1f, 0.94f, 0.72f, 0.65f), new Vector2(0f, -2f));

        StartCoroutine(AnimateLogoTiles());
    }

    IEnumerator AnimateLogoTiles()
    {
        while (logoTileRects.Count > 0)
        {
            float t = Time.unscaledTime * 2.2f;
            for (int i = 0; i < logoTileRects.Count; i++)
            {
                if (logoTileRects[i] == null) continue;
                float bob = Mathf.Sin(t + i * 0.55f) * 6.5f;
                logoTileRects[i].anchoredPosition = logoTileBasePos[i] + new Vector2(0f, bob);
            }
            yield return null;
        }
    }

    TextMeshProUGUI StyleMenuButtonWithIcon(
        string buttonName,
        Vector2 bottomPos,
        Vector2 size,
        string bgSpriteName,
        string iconSpriteName,
        string caption,
        float fontSize,
        Color textColor,
        Color iconColor,
        float iconSize,
        bool isPrimary)
    {
        Transform tr = mainCanvas.transform.Find(buttonName);
        if (tr == null) return null;

        RectTransform rect = tr as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = bottomPos;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        Image img = tr.GetComponent<Image>();
        if (img != null)
        {
            Sprite sp = UITheme.LoadProSprite(bgSpriteName) ?? UITheme.FallbackRoundedSprite;
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            img.color = Color.white;
        }

        // Gắn icon vector sắc nét bên trái chữ
        Sprite iconSp = UITheme.LoadProSprite(iconSpriteName);
        if (iconSp != null && tr.Find("BtnIcon") == null)
        {
            GameObject iconObj = UITheme.CreateImageObject("BtnIcon", tr, iconSp, iconColor, sliced: false, raycastTarget: false);
            RectTransform iRect = iconObj.GetComponent<RectTransform>();
            iRect.anchorMin = iRect.anchorMax = new Vector2(0f, 0.5f);
            iRect.pivot = new Vector2(0.5f, 0.5f);
            iRect.anchoredPosition = new Vector2(isPrimary ? 78f : 50f, 3f);
            iRect.sizeDelta = Vector2.one * iconSize;
            iconObj.GetComponent<Image>().preserveAspect = true;
            if (iconColor == Color.white)
                UITheme.AddShadow(iconObj, new Color(0.05f, 0.14f, 0.08f, 0.55f), new Vector2(2f, -3f));
        }

        TextMeshProUGUI label = tr.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null)
            label = UITheme.CreateText("ButtonLabel", tr, caption, fontSize, textColor);
        else
        {
            UITheme.ApplyCleanFont(label);
            label.text = caption;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.color = textColor;
            label.alignment = TextAlignmentOptions.Center;
        }

        label.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform lRect = label.rectTransform;
        lRect.anchorMin = Vector2.zero;
        lRect.anchorMax = Vector2.one;
        lRect.offsetMin = new Vector2(isPrimary ? 96f : 72f, 10f);
        lRect.offsetMax = new Vector2(-24f, -4f);

        if (textColor == Color.white)
            UITheme.AddShadow(label.gameObject, new Color(0.05f, 0.14f, 0.08f, 0.78f), new Vector2(2f, -3f));

        UITheme.AddShadow(tr.gameObject, new Color(0.10f, 0.05f, 0.02f, 0.50f), new Vector2(0f, -10f));
        UITheme.AttachButtonJuice(tr.gameObject, 0.94f);

        if (isPrimary)
            StartCoroutine(PulsePlayButton(tr));

        return label;
    }

    void CreateTopHudBar()
    {
        float topOffset = UITheme.GetSafeTopOffset(mainCanvas);
        Sprite headerSprite = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite coinSprite = UITheme.LoadProSprite("icon_coin");

        if (mainCanvas.transform.Find("MenuStatsPill") == null)
        {
            Sprite starSprite = UITheme.LoadProSprite("icon_star");
            GameObject pill = UITheme.CreateImageObject("MenuStatsPill", mainCanvas.transform, headerSprite, Color.white, sliced: true, raycastTarget: true);
            RectTransform rect = pill.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(34f, -32f - topOffset);
            rect.sizeDelta = new Vector2(465f, 88f);
            UITheme.AddShadow(pill, new Color(0.10f, 0.05f, 0.02f, 0.42f), new Vector2(0f, -6f));

            Button pillBtn = pill.AddComponent<Button>();
            pillBtn.targetGraphic = pill.GetComponent<Image>();
            pillBtn.onClick.AddListener(OpenCoinShopModal);
            UITheme.AttachButtonJuice(pill, 0.96f);

            if (coinSprite != null)
            {
                GameObject coinObj = UITheme.CreateImageObject("CoinIcon", pill.transform, coinSprite, Color.white, sliced: false, raycastTarget: false);
                RectTransform cRect = coinObj.GetComponent<RectTransform>();
                cRect.anchorMin = cRect.anchorMax = new Vector2(0f, 0.5f);
                cRect.pivot = new Vector2(0.5f, 0.5f);
                cRect.anchoredPosition = new Vector2(46f, 0f);
                cRect.sizeDelta = new Vector2(54f, 54f);
                coinObj.GetComponent<Image>().preserveAspect = true;
                statsCoinIconRect = cRect;
            }

            statsText = UITheme.CreateText("StatsText", pill.transform, "", 29f, UITheme.GoldSoft);
            RectTransform tRect = statsText.rectTransform;
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(0f, 1f);
            tRect.pivot = new Vector2(0f, 0.5f);
            tRect.anchoredPosition = new Vector2(82f, 0f);
            tRect.sizeDelta = new Vector2(158f, 0f);
            statsText.alignment = TextAlignmentOptions.MidlineLeft;
            UITheme.AddShadow(statsText.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));

            GameObject divider = UITheme.CreateImageObject("StatsDivider", pill.transform, null, new Color(1f, 0.92f, 0.72f, 0.28f), sliced: false, raycastTarget: false);
            RectTransform dRect = divider.GetComponent<RectTransform>();
            dRect.anchorMin = dRect.anchorMax = new Vector2(0f, 0.5f);
            dRect.pivot = new Vector2(0.5f, 0.5f);
            dRect.anchoredPosition = new Vector2(252f, 0f);
            dRect.sizeDelta = new Vector2(2f, 44f);

            if (starSprite != null)
            {
                GameObject starObj = UITheme.CreateImageObject("StarIcon", pill.transform, starSprite, Color.white, sliced: false, raycastTarget: false);
                RectTransform sRect = starObj.GetComponent<RectTransform>();
                sRect.anchorMin = sRect.anchorMax = new Vector2(0f, 0.5f);
                sRect.pivot = new Vector2(0.5f, 0.5f);
                sRect.anchoredPosition = new Vector2(292f, 0f);
                sRect.sizeDelta = new Vector2(46f, 46f);
                starObj.GetComponent<Image>().preserveAspect = true;
            }

            statsStarText = UITheme.CreateText("StatsStarText", pill.transform, "", 29f, Color.white);
            RectTransform stRect = statsStarText.rectTransform;
            stRect.anchorMin = new Vector2(0f, 0f);
            stRect.anchorMax = new Vector2(1f, 1f);
            stRect.offsetMin = new Vector2(starSprite != null ? 324f : 266f, 6f);
            stRect.offsetMax = new Vector2(-18f, -6f);
            statsStarText.alignment = TextAlignmentOptions.MidlineLeft;
            UITheme.AddShadow(statsStarText.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));
        }

        if (mainCanvas.transform.Find("MenuShopButton") == null)
        {
            Sprite shopSp = UITheme.LoadProSprite("btn_circle_shop") ?? UITheme.FallbackCircleSprite;
            GameObject shopObj = UITheme.CreateImageObject("MenuShopButton", mainCanvas.transform, shopSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform shRect = shopObj.GetComponent<RectTransform>();
            shRect.anchorMin = shRect.anchorMax = new Vector2(1f, 1f);
            shRect.pivot = new Vector2(0.5f, 0.5f);
            shRect.anchoredPosition = new Vector2(-190f, -76f - topOffset);
            shRect.sizeDelta = new Vector2(92f, 92f);
            shopObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(shopObj, new Color(0.06f, 0.14f, 0.08f, 0.42f), new Vector2(0f, -6f));

            Button shopBtn = shopObj.AddComponent<Button>();
            shopBtn.targetGraphic = shopObj.GetComponent<Image>();
            shopBtn.onClick.AddListener(OpenCoinShopModal);
            UITheme.AttachButtonJuice(shopObj, 0.90f);

            Sprite gearSp = UITheme.LoadProSprite("btn_circle_settings") ?? UITheme.FallbackCircleSprite;
            GameObject gearObj = UITheme.CreateImageObject("MenuSettingsButton", mainCanvas.transform, gearSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform gRect = gearObj.GetComponent<RectTransform>();
            gRect.anchorMin = gRect.anchorMax = new Vector2(1f, 1f);
            gRect.pivot = new Vector2(0.5f, 0.5f);
            gRect.anchoredPosition = new Vector2(-82f, -76f - topOffset);
            gRect.sizeDelta = new Vector2(92f, 92f);
            gearObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(gearObj, new Color(0.06f, 0.06f, 0.10f, 0.42f), new Vector2(0f, -6f));

            Button gearBtn = gearObj.AddComponent<Button>();
            gearBtn.targetGraphic = gearObj.GetComponent<Image>();
            gearBtn.onClick.AddListener(OpenSettingsModal);
            UITheme.AttachButtonJuice(gearObj, 0.90f);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (mainCanvas.transform.Find("AdminTestButton") == null)
        {
            Sprite coralSp = UITheme.LoadProSprite("btn_coral_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject admObj = UITheme.CreateImageObject("AdminTestButton", mainCanvas.transform, coralSp, Color.white, true, true);
            RectTransform ar = admObj.GetComponent<RectTransform>();
            ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f);
            ar.pivot = new Vector2(0f, 1f);
            ar.anchoredPosition = new Vector2(34f, -132f - topOffset);
            ar.sizeDelta = new Vector2(194f, 54f);
            UITheme.AddShadow(admObj, new Color(0.24f, 0.04f, 0.02f, 0.40f), new Vector2(0f, -5f));

            Button admBtn = admObj.AddComponent<Button>();
            admBtn.targetGraphic = admObj.GetComponent<Image>();
            admBtn.onClick.AddListener(OpenAdminTestModal);
            UITheme.AttachButtonJuice(admObj, 0.92f);

            TextMeshProUGUI admTxt = UITheme.CreateText("Txt", admObj.transform, "ADMIN TEST", 22f, Color.white);
            UITheme.Stretch(admTxt.rectTransform, 6f);
        }
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void OpenAdminTestModal()
    {
        GameObject card;
        CreateHubModalShell("BẢNG TEST ADMIN", 980f, out card);

        CreateSettingPillRow(card.transform, "AdmUnlockAll", "MỞ KHÓA TẤT CẢ + 9.999 VÀNG", "btn_gold_ribbon", new Vector2(0f, 264f), () =>
        {
            AdminTestTools.UnlockAllAndGrantGold(9999);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
            if (mainCanvas != null) GameVFX.SpawnConfettiBurst(this, mainCanvas.transform, 42);
            RefreshPlayerInfo();
            ShowMenuToast("ADMIN: Đã mở 80 màn (3 sao), giao diện, vệt kéo & +9.999 vàng!");
            CloseActiveHubModal();
        }, darkText: true);

        CreateSettingPillRow(card.transform, "AdmGold", "+5.000 VÀNG NHANH", "btn_emerald_pill", new Vector2(0f, 168f), () =>
        {
            AdminTestTools.GrantGold(5000);
            if (SoundManager.instance != null) SoundManager.instance.PlayCoin();
            GameVFX.SpawnCoinBurst(this, card.transform.position, statsCoinIconRect, 8);
            RefreshPlayerInfo();
            ShowMenuToast("ADMIN: Đã cộng +5.000 vàng!");
        });

        CreateSettingPillRow(card.transform, "AdmLevels", "MỞ KHÓA 80 MÀN (3 SAO)", "btn_sky_pill", new Vector2(0f, 72f), () =>
        {
            AdminTestTools.UnlockAllLevelsThreeStars();
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
            RefreshPlayerInfo();
            ShowMenuToast("ADMIN: Đã mở khóa toàn bộ 80 màn với 3 sao!");
        });

        CreateSettingPillRow(card.transform, "AdmVocab", "NẠP 20 TỪ MẪU VÀO SỔ TAY", "btn_sky_pill", new Vector2(0f, -24f), () =>
        {
            AdminTestTools.SeedSampleVocabulary();
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            RefreshPlayerInfo();
            ShowMenuToast("ADMIN: Đã nạp 20 từ vựng mẫu + 4 từ ghim!");
        });

        CreateSettingPillRow(card.transform, "AdmDaily", "RESET LƯỢT NGÀY & TUTORIAL MÀN 1", "btn_emerald_pill", new Vector2(0f, -120f), () =>
        {
            AdminTestTools.ResetDailyTimersAndTutorial();
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            RefreshPlayerInfo();
            ShowMenuToast("ADMIN: Đã làm mới quà ngày, vòng quay, quảng cáo & tutorial!");
        });

        CreateSettingPillRow(card.transform, "AdmFreshReset", "ĐẶT LẠI TÀI KHOẢN MỚI (TÂN THỦ)", "btn_coral_pill", new Vector2(0f, -216f), () =>
        {
            CloseActiveHubModal();
            ConfirmResetData();
        });

        TextMeshProUGUI note = UITheme.CreateText("AdminNote", card.transform,
            "Chỉ có trong Unity Editor và Development Build", 20f, UITheme.TextMuted, FontStyles.Normal);
        RectTransform nr = note.rectTransform;
        nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f);
        nr.anchoredPosition = new Vector2(0f, -296f);
        nr.sizeDelta = new Vector2(780f, 40f);
    }

#endif

    void CreateFooterWorldPill(float bottomOffset)
    {
        if (mainCanvas.transform.Find("MenuFooterPill") != null) return;

        Sprite headerSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject footer = UITheme.CreateImageObject("MenuFooterPill", mainCanvas.transform, headerSp, new Color(1f, 1f, 1f, 0.94f), sliced: true, raycastTarget: true);
        RectTransform fRect = footer.GetComponent<RectTransform>();
        fRect.anchorMin = fRect.anchorMax = new Vector2(0.5f, 0f);
        fRect.pivot = new Vector2(0.5f, 0.5f);
        fRect.anchoredPosition = new Vector2(0f, 98f + bottomOffset);
        fRect.sizeDelta = new Vector2(700f, 68f);

        Button fBtn = footer.AddComponent<Button>();
        fBtn.targetGraphic = footer.GetComponent<Image>();
        fBtn.onClick.AddListener(OpenPlayerProfileModal);
        UITheme.AttachButtonJuice(footer, 0.96f);

        footerWorldText = UITheme.CreateText("FooterText", footer.transform, "", 24f, UITheme.GoldSoft);
        UITheme.Stretch(footerWorldText.rectTransform, 14f);
    }

    void RefreshPlayerInfo()
    {
        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 0);
        int coins = PlayerProfile.GetCoins();
        int stars = PlayerProfile.GetTotalStars(PlayerProfile.TotalGameLevels);
        int currentLevel = Mathf.Clamp(unlocked + 1, 1, PlayerProfile.TotalGameLevels);
        string rank = PlayerProfile.GetPlayerRankTitle();

        if (statsText != null)
            statsText.text = coins.ToString();

        if (statsStarText != null)
            statsStarText.text = stars.ToString();

        if (playButtonLabel != null)
            playButtonLabel.text = unlocked > 0 ? $"BẢN ĐỒ · MÀN {currentLevel}" : "BẮT ĐẦU";

        if (footerWorldText != null)
        {
            string zone = unlocked < 10 ? "Mùa Đông"
                : (unlocked < 20 ? "Sa Mạc"
                : (unlocked < 30 ? "Rừng Xanh"
                : (unlocked < 40 ? "Núi Lửa"
                : (unlocked < 50 ? "Đại Dương"
                : (unlocked < 60 ? "Ngân Hà"
                : (unlocked < 70 ? "Anh Đào" : "Thành Mây"))))));
            footerWorldText.text = $"{rank}  •  {zone} ({Mathf.Clamp(unlocked, 0, PlayerProfile.TotalGameLevels)}/{PlayerProfile.TotalGameLevels})";
        }


    }

    void CreateFeatureHubDock(float bottomOffset)
    {
        if (mainCanvas.transform.Find("FeatureHubDock") != null) return;

        GameObject dock = new GameObject("FeatureHubDock", typeof(RectTransform));
        dock.layer = mainCanvas.gameObject.layer;
        dock.transform.SetParent(mainCanvas.transform, false);
        RectTransform dRect = dock.GetComponent<RectTransform>();
        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0f);
        dRect.pivot = new Vector2(0.5f, 0.5f);
        dRect.anchoredPosition = new Vector2(0f, 434f + bottomOffset);
        dRect.sizeDelta = new Vector2(960f, 150f);

        CreateHubButton(dock.transform, "BtnDailyGift", "btn_circle_gift", "Quà Ngày", -348f, OpenDailyLoginModal);
        CreateHubButton(dock.transform, "BtnLuckyWheel", "btn_circle_wheel", "Vòng Quay", -174f, OpenLuckyWheelModal);
        CreateHubButton(dock.transform, "BtnDailyChallenge", "btn_circle_daily", "Thử Thách", 0f, OpenChallengeHubModal);
        CreateHubButton(dock.transform, "BtnQuests", "btn_circle_quests", "Nhiệm Vụ", 174f, () => OpenQuestsAndAchievementsModal(true));
        CreateHubButton(dock.transform, "BtnVocabBook", "btn_circle_book", "Từ Vựng", 348f, () => OpenVocabModal(false));
    }

    GameObject CreateHubButton(Transform parent, string name, string spriteName, string caption, float posX, UnityEngine.Events.UnityAction onClick)
    {
        Sprite sp = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackCircleSprite;
        GameObject btnObj = UITheme.CreateImageObject(name, parent, sp, Color.white, sliced: false, raycastTarget: true);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(posX, 26f);
        rt.sizeDelta = new Vector2(118f, 118f);
        btnObj.GetComponent<Image>().preserveAspect = true;
        UITheme.AddShadow(btnObj, new Color(0.08f, 0.04f, 0.02f, 0.45f), new Vector2(0f, -6f));

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnObj.GetComponent<Image>();
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(btnObj, 0.90f);

        Sprite pillSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject pill = UITheme.CreateImageObject("LabelPill", btnObj.transform, pillSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform pr = pill.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
        pr.pivot = new Vector2(0.5f, 1f);
        pr.anchoredPosition = new Vector2(0f, -6f);
        pr.sizeDelta = new Vector2(166f, 38f);

        TextMeshProUGUI lbl = UITheme.CreateText("Caption", pill.transform, caption, 27f, Color.white);
        lbl.textWrappingMode = TextWrappingModes.NoWrap;
        lbl.enableAutoSizing = true;
        lbl.fontSizeMin = 22f;
        lbl.fontSizeMax = 27f;
        UITheme.Stretch(lbl.rectTransform, 4f);

        GameObject dot = UITheme.CreateImageObject("NotifDot", btnObj.transform, UITheme.FallbackCircleSprite, new Color(0.96f, 0.24f, 0.22f, 1f), sliced: false, raycastTarget: false);
        RectTransform dr = dot.GetComponent<RectTransform>();
        dr.anchorMin = dr.anchorMax = new Vector2(1f, 1f);
        dr.anchoredPosition = new Vector2(-8f, -8f);
        dr.sizeDelta = new Vector2(22f, 22f);
        dot.SetActive(false);
        return dot;
    }

    void CloseActiveHubModal()
    {
        if (activeHubModal != null)
        {
            WordPronouncer.Stop();
            activeHubModal.SetActive(false);
            Destroy(activeHubModal);
            activeHubModal = null;
        }
    }

    Transform CreateHubModalShell(string title, float cardHeight, out GameObject cardOut)
    {
        CloseActiveHubModal();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        activeHubModal = new GameObject("HubModalOverlay", typeof(RectTransform));
        activeHubModal.layer = mainCanvas.gameObject.layer;
        activeHubModal.transform.SetParent(mainCanvas.transform, false);
        UITheme.Stretch(activeHubModal.GetComponent<RectTransform>());

        GameObject backdrop = UITheme.CreateImageObject("DimBackdrop", activeHubModal.transform, null, UITheme.BackdropDim, sliced: false, raycastTarget: true);
        UITheme.Stretch(backdrop.GetComponent<RectTransform>());
        Button dimBtn = backdrop.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(CloseActiveHubModal);

        Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
        GameObject card = UITheme.CreateImageObject("ModalCard", activeHubModal.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform cr = card.GetComponent<RectTransform>();
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
        cr.sizeDelta = new Vector2(900f, cardHeight);
        UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.52f), new Vector2(0f, -14f));

        Sprite ribSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
        GameObject ribbon = UITheme.CreateImageObject("Ribbon", card.transform, ribSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rr = ribbon.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
        rr.pivot = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = new Vector2(0f, -8f);
        rr.sizeDelta = new Vector2(540f, 94f);
        TextMeshProUGUI rTxt = UITheme.CreateText("RibbonTxt", ribbon.transform, title, 36f, UITheme.WoodDark);
        UITheme.Stretch(rTxt.rectTransform, 8f);

        Sprite emSp = UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
        GameObject closeObj = UITheme.CreateImageObject("CloseBtn", card.transform, emSp, Color.white, sliced: true, raycastTarget: true);
        RectTransform clr = closeObj.GetComponent<RectTransform>();
        clr.anchorMin = clr.anchorMax = new Vector2(0.5f, 0f);
        clr.anchoredPosition = new Vector2(0f, 76f);
        clr.sizeDelta = new Vector2(340f, 88f);
        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.targetGraphic = closeObj.GetComponent<Image>();
        closeBtn.onClick.AddListener(CloseActiveHubModal);
        UITheme.AttachButtonJuice(closeObj, 0.92f);
        TextMeshProUGUI cTxt = UITheme.CreateText("CloseTxt", closeObj.transform, "ĐÓNG", 32f, Color.white);
        UITheme.Stretch(cTxt.rectTransform, 6f);

        if (menuToastGroup != null) menuToastGroup.transform.SetAsLastSibling();
        if (fadeGroup != null) fadeGroup.transform.SetAsLastSibling();
        StartCoroutine(PopupBounceRoutine(card.transform));
        cardOut = card;
        return card.transform;
    }

    void OpenDailyLoginModal()
    {
        GameObject card;
        CreateHubModalShell("QUÀ ĐIỂM DANH 7 NGÀY", 920f, out card);

        int currentDay = PlayerProfile.GetCurrentLoginDayIndex();
        bool canClaim = PlayerProfile.CanClaimDailyLogin();
        int streak = PlayerPrefs.GetInt(PlayerProfile.KeyLoginStreak, 0);

        for (int d = 0; d < 7; d++)
        {
            int col = d < 4 ? d : d - 4;
            int row = d < 4 ? 0 : 1;
            float x = row == 0 ? (-285f + col * 190f) : (-190f + col * 190f);
            float y = row == 0 ? 180f : -20f;

            bool claimed = d < (streak % 7) || (!canClaim && d == currentDay);
            bool isToday = canClaim && d == currentDay;
            Sprite tileSp = UITheme.LoadProSprite(isToday ? "tile_hinted" : (claimed ? "tile_correct" : "tile_revealed")) ?? UITheme.FallbackRoundedSprite;

            GameObject dayCard = UITheme.CreateImageObject($"Day_{d}", card.transform, tileSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform dr = dayCard.GetComponent<RectTransform>();
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
            dr.anchoredPosition = new Vector2(x, y);
            dr.sizeDelta = new Vector2(168f, 174f);

            TextMeshProUGUI dLbl = UITheme.CreateText("DayNum", dayCard.transform, $"Ngày {d + 1}", 24f, claimed ? Color.white : UITheme.WoodDark);
            RectTransform dnr = dLbl.rectTransform;
            dnr.anchorMin = new Vector2(0f, 0.65f);
            dnr.anchorMax = new Vector2(1f, 0.96f);
            dnr.offsetMin = Vector2.zero;
            dnr.offsetMax = Vector2.zero;

            TextMeshProUGUI rLbl = UITheme.CreateText("Reward", dayCard.transform, $"+{PlayerProfile.DailyLoginRewards[d]}\nvàng", 28f, claimed ? Color.white : UITheme.WoodDark);
            RectTransform rr = rLbl.rectTransform;
            rr.anchorMin = new Vector2(0f, 0.08f);
            rr.anchorMax = new Vector2(1f, 0.65f);
            rr.offsetMin = Vector2.zero;
            rr.offsetMax = Vector2.zero;
        }

        Sprite ctaSp = UITheme.LoadProSprite(canClaim ? "btn_gold_ribbon" : "btn_sky_pill") ?? UITheme.FallbackRoundedSprite;
        GameObject claimObj = UITheme.CreateImageObject("ClaimDailyBtn", card.transform, ctaSp, canClaim ? Color.white : UITheme.MutedTint, sliced: true, raycastTarget: true);
        RectTransform clr = claimObj.GetComponent<RectTransform>();
        clr.anchorMin = clr.anchorMax = new Vector2(0.5f, 0.5f);
        clr.anchoredPosition = new Vector2(0f, -205f);
        clr.sizeDelta = new Vector2(480f, 96f);
        Button claimBtn = claimObj.AddComponent<Button>();
        claimBtn.targetGraphic = claimObj.GetComponent<Image>();
        claimBtn.interactable = canClaim;
        claimBtn.onClick.AddListener(() =>
        {
            int gold = PlayerProfile.ClaimDailyLogin();
            if (gold > 0)
            {
                if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                if (gold >= 85 && mainCanvas != null)
                    GameVFX.SpawnConfettiBurst(this, mainCanvas.transform, 38);
                RefreshPlayerInfo();
                ShowMenuToast($"Nhận quà điểm danh +{gold} vàng!");
                CloseActiveHubModal();
            }
        });
        UITheme.AttachButtonJuice(claimObj, 0.93f);
        TextMeshProUGUI cTxt = UITheme.CreateText("ClaimTxt", claimObj.transform, canClaim ? $"NHẬN +{PlayerProfile.DailyLoginRewards[currentDay]} VÀNG" : "HÔM NAY ĐÃ NHẬN", 32f, canClaim ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(cTxt.rectTransform, 6f);
    }

    void OpenChallengeHubModal()
    {
        GameObject card;
        CreateHubModalShell("CHẾ ĐỘ THỬ THÁCH", 940f, out card);

        bool dailyDone = PlayerProfile.IsDailyChallengeCompletedToday();
        int bestEndless = PlayerProfile.GetBestEndlessStreak();

        // Card 1: Daily Challenge
        GameObject dailyCard = UITheme.CreateImageObject("DailyChallengeCard", card.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
        RectTransform dcr = dailyCard.GetComponent<RectTransform>();
        dcr.anchorMin = dcr.anchorMax = new Vector2(0.5f, 0.5f);
        dcr.anchoredPosition = new Vector2(0f, 175f);
        dcr.sizeDelta = new Vector2(740f, 220f);

        TextMeshProUGUI dTitle = UITheme.CreateText("DailyTitle", dailyCard.transform, "THỬ THÁCH HẰNG NGÀY", 30f, UITheme.WoodDark);
        RectTransform dtr = dTitle.rectTransform;
        dtr.anchorMin = new Vector2(0f, 0.68f); dtr.anchorMax = new Vector2(1f, 0.94f);
        dtr.offsetMin = Vector2.zero; dtr.offsetMax = Vector2.zero;

        TextMeshProUGUI dDesc = UITheme.CreateText("DailyDesc", dailyCard.transform,
            dailyDone ? "Hôm nay đã nhận thưởng. Bạn vẫn có thể luyện lại." : "Nhận thêm 35 vàng khi thắng lần đầu hôm nay.",
            23f, UITheme.TextMuted, FontStyles.Normal);
        RectTransform ddr = dDesc.rectTransform;
        ddr.anchorMin = new Vector2(0f, 0.44f); ddr.anchorMax = new Vector2(1f, 0.70f);
        ddr.offsetMin = new Vector2(24f, 0f); ddr.offsetMax = new Vector2(-24f, 0f);

        CreateSettingPillRow(dailyCard.transform, "BtnStartDaily", dailyDone ? "CHƠI LẠI THỬ THÁCH NGÀY" : "CHƠI THỬ THÁCH NGÀY (+35)", "btn_emerald_pill", new Vector2(0f, -56f), LaunchDailyChallenge);

        // Card 2: Endless Marathon Mode
        GameObject endCard = UITheme.CreateImageObject("EndlessModeCard", card.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
        RectTransform ecr = endCard.GetComponent<RectTransform>();
        ecr.anchorMin = ecr.anchorMax = new Vector2(0.5f, 0.5f);
        ecr.anchoredPosition = new Vector2(0f, -92f);
        ecr.sizeDelta = new Vector2(740f, 268f);

        TextMeshProUGUI eTitle = UITheme.CreateText("EndlessTitle", endCard.transform, "CHẾ ĐỘ VÔ TẬN (ENDLESS)", 30f, UITheme.WoodDark);
        RectTransform etr = eTitle.rectTransform;
        etr.anchorMin = new Vector2(0f, 0.74f); etr.anchorMax = new Vector2(1f, 0.95f);
        etr.offsetMin = Vector2.zero; etr.offsetMax = Vector2.zero;

        TextMeshProUGUI eDesc = UITheme.CreateText("EndlessDesc", endCard.transform,
            $"Chinh phục liên tiếp • Thưởng +25 vàng mỗi 3 màn\nKỷ lục hiện tại: {bestEndless} màn liên tiếp",
            21f, UITheme.TextMuted, FontStyles.Normal);
        eDesc.lineSpacing = 4f;
        RectTransform edr = eDesc.rectTransform;
        edr.anchorMin = new Vector2(0f, 0.40f); edr.anchorMax = new Vector2(1f, 0.74f);
        edr.offsetMin = new Vector2(24f, 0f); edr.offsetMax = new Vector2(-24f, 0f);

        CreateSettingPillRow(endCard.transform, "BtnStartEndless", "BẮT ĐẦU VÔ TẬN", "btn_gold_ribbon", new Vector2(0f, -74f), LaunchEndlessMode, darkText: true);
    }

    void LaunchDailyChallenge()
    {
        if (changingScene) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 1);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 0);
        PlayerPrefs.Save();

        ChangeScene("Gameplay");
    }

    void LaunchEndlessMode()
    {
        if (changingScene) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 1);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.Save();

        ChangeScene("Gameplay");
    }

    RectTransform CreateModalScrollArea(Transform card, float topY, float bottomY, out GameObject contentObj)
    {
        GameObject srObj = new GameObject("ModalScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        srObj.transform.SetParent(card, false);
        RectTransform srRect = srObj.GetComponent<RectTransform>();
        srRect.anchorMin = new Vector2(0f, 0f);
        srRect.anchorMax = new Vector2(1f, 1f);
        srRect.offsetMin = new Vector2(44f, bottomY);
        srRect.offsetMax = new Vector2(-44f, -topY);

        Image srBg = srObj.GetComponent<Image>();
        srBg.color = new Color(0f, 0f, 0f, 0f);
        srBg.raycastTarget = true;

        ScrollRect sr = srObj.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.inertia = true;
        sr.decelerationRate = 0.135f;
        sr.scrollSensitivity = 35f;
        sr.viewport = srRect;
        sr.movementType = ScrollRect.MovementType.Elastic;

        contentObj = new GameObject("Content", typeof(RectTransform));
        contentObj.transform.SetParent(srObj.transform, false);
        RectTransform cRect = contentObj.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0f, 1f);
        cRect.anchorMax = new Vector2(1f, 1f);
        cRect.pivot = new Vector2(0.5f, 1f);
        cRect.offsetMin = Vector2.zero;
        cRect.offsetMax = Vector2.zero;
        cRect.anchoredPosition = Vector2.zero;
        sr.content = cRect;
        return cRect;
    }

    private static readonly (string word, string meaning)[] StarterQuizBank =
    {
        ("STAR", "Ngôi sao"),
        ("BOOK", "Quyển sách"),
        ("TREE", "Cái cây"),
        ("SNOW", "Tuyết rơi"),
        ("OCEAN", "Đại dương"),
        ("LIGHT", "Ánh sáng"),
        ("DREAM", "Giấc mơ"),
        ("CLOUD", "Đám mây"),
        ("FIRE", "Ngọn lửa"),
        ("WIND", "Cơn gió"),
        ("RIVER", "Dòng sông"),
        ("GOLD", "Vàng ròng")
    };

    private int vocabQuizStreak = 0;
    private bool quizStarredOnly = false;

    void OpenVocabModal(bool showQuizTab = false)
    {
        GameObject card;
        CreateHubModalShell(showQuizTab ? "ÔN TẬP TỪ VỰNG" : "SỔ TAY TỪ VỰNG", 1080f, out card);
        var learnedEntries = PlayerProfile.GetLearnedVocab();

        Sprite listSp = UITheme.LoadProSprite(!showQuizTab ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite quizSp = UITheme.LoadProSprite(showQuizTab ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;

        GameObject lTab = UITheme.CreateImageObject("TabVocabList", card.transform, listSp, Color.white, true, true);
        RectTransform ltr = lTab.GetComponent<RectTransform>();
        ltr.anchorMin = ltr.anchorMax = new Vector2(0.5f, 1f);
        ltr.anchoredPosition = new Vector2(-195f, -96f);
        ltr.sizeDelta = new Vector2(360f, 68f);
        Button lb = lTab.AddComponent<Button>();
        lb.targetGraphic = lTab.GetComponent<Image>();
        lb.onClick.AddListener(() => OpenVocabModal(false));
        UITheme.AttachButtonJuice(lTab, 0.94f);
        TextMeshProUGUI ltl = UITheme.CreateText("Txt", lTab.transform, $"SỔ TỪ ({learnedEntries.Count})", 24f, !showQuizTab ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(ltl.rectTransform, 4f);

        GameObject qTab = UITheme.CreateImageObject("TabVocabQuiz", card.transform, quizSp, Color.white, true, true);
        RectTransform qtr = qTab.GetComponent<RectTransform>();
        qtr.anchorMin = qtr.anchorMax = new Vector2(0.5f, 1f);
        qtr.anchoredPosition = new Vector2(195f, -96f);
        qtr.sizeDelta = new Vector2(360f, 68f);
        Button qb = qTab.AddComponent<Button>();
        qb.targetGraphic = qTab.GetComponent<Image>();
        qb.onClick.AddListener(() => OpenVocabModal(true));
        UITheme.AttachButtonJuice(qTab, 0.94f);
        int remQuiz = PlayerProfile.GetRemainingQuizRewardsToday();
        string qTabLbl = remQuiz > 0 ? $"ÔN TẬP +{PlayerProfile.QuizCoinReward}" : "ÔN TẬP NHANH";
        TextMeshProUGUI qtl = UITheme.CreateText("Txt", qTab.transform, qTabLbl, 24f, showQuizTab ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(qtl.rectTransform, 4f);

        if (!showQuizTab)
        {
            GameObject content;
            RectTransform cRect = CreateModalScrollArea(card.transform, 146f, 148f, out content);

            if (learnedEntries.Count == 0)
            {
                cRect.sizeDelta = new Vector2(0f, 260f);
                TextMeshProUGUI empty = UITheme.CreateText("EmptyVocab", content.transform, "Sổ tay chưa có từ nào.\nHãy hoàn thành màn chơi đầu tiên hoặc chuyển sang tab Ôn Tập để luyện từ vựng ngay!", 29f, UITheme.WoodDark, FontStyles.Normal);
                UITheme.Stretch(empty.rectTransform, 24f);
                return;
            }

            const float rowH = 82f;
            const float gap = 12f;
            cRect.sizeDelta = new Vector2(0f, learnedEntries.Count * (rowH + gap) + 12f);
            Sprite spkSp = UITheme.LoadProSprite("icon_sfx_on") ?? UITheme.FallbackCircleSprite;
            Sprite starFullSp = UITheme.LoadProSprite("icon_star") ?? UITheme.FallbackCircleSprite;
            Sprite starEmptySp = UITheme.LoadProSprite("icon_star_empty") ?? starFullSp;

            for (int i = 0; i < learnedEntries.Count; i++)
            {
                string spokenWord = learnedEntries[i].word;
                bool isStarred = PlayerProfile.IsVocabStarred(spokenWord);

                GameObject row = UITheme.CreateImageObject($"VocabRow_{i}", content.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.88f), sliced: true, raycastTarget: true);
                RectTransform rr = row.GetComponent<RectTransform>();
                rr.anchorMin = new Vector2(0f, 1f);
                rr.anchorMax = new Vector2(1f, 1f);
                rr.pivot = new Vector2(0.5f, 1f);
                rr.anchoredPosition = new Vector2(0f, -i * (rowH + gap));
                rr.sizeDelta = new Vector2(0f, rowH);

                Button rowBtn = row.AddComponent<Button>();
                rowBtn.targetGraphic = row.GetComponent<Image>();
                rowBtn.onClick.AddListener(() =>
                {
                    WordPronouncer.Speak(spokenWord);
                    GameVFX.SpawnStarSparkles(this, row.transform, new Vector2(-280f, 0f), UITheme.Gold, 6, 0.65f);
                    ShowMenuToast($"Phát âm: {spokenWord}");
                });
                UITheme.AttachButtonJuice(row, 0.97f);

                GameObject spk = UITheme.CreateImageObject("SpeakIcon", row.transform, spkSp, Color.white, false, false);
                RectTransform sr = spk.GetComponent<RectTransform>();
                sr.anchorMin = sr.anchorMax = new Vector2(0f, 0.5f);
                sr.anchoredPosition = new Vector2(38f, 0f);
                sr.sizeDelta = new Vector2(44f, 44f);
                spk.GetComponent<Image>().preserveAspect = true;

                TextMeshProUGUI wordTxt = UITheme.CreateText("Word", row.transform, learnedEntries[i].word, 28f, UITheme.WoodDark);
                wordTxt.alignment = TextAlignmentOptions.MidlineLeft;
                RectTransform wr = wordTxt.rectTransform;
                wr.anchorMin = new Vector2(0f, 0f);
                wr.anchorMax = new Vector2(0.40f, 1f);
                wr.offsetMin = new Vector2(74f, 4f);
                wr.offsetMax = new Vector2(-6f, -4f);

                TextMeshProUGUI meanTxt = UITheme.CreateText("Meaning", row.transform, learnedEntries[i].meaning, 24f, UITheme.TextMuted, FontStyles.Normal);
                meanTxt.alignment = TextAlignmentOptions.MidlineRight;
                RectTransform mr = meanTxt.rectTransform;
                mr.anchorMin = new Vector2(0.40f, 0f);
                mr.anchorMax = new Vector2(1f, 1f);
                mr.offsetMin = new Vector2(6f, 4f);
                mr.offsetMax = new Vector2(-78f, -4f);

                GameObject starBtnObj = UITheme.CreateImageObject("StarToggleBtn", row.transform, isStarred ? starFullSp : starEmptySp, Color.white, false, true);
                RectTransform stR = starBtnObj.GetComponent<RectTransform>();
                stR.anchorMin = stR.anchorMax = new Vector2(1f, 0.5f);
                stR.anchoredPosition = new Vector2(-40f, 0f);
                stR.sizeDelta = new Vector2(46f, 46f);
                Image starImg = starBtnObj.GetComponent<Image>();
                starImg.preserveAspect = true;

                Button starBtn = starBtnObj.AddComponent<Button>();
                starBtn.targetGraphic = starImg;
                starBtn.onClick.AddListener(() =>
                {
                    bool nowStarred = PlayerProfile.ToggleVocabStarred(spokenWord);
                    starImg.sprite = nowStarred ? starFullSp : starEmptySp;
                    if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
                    if (nowStarred)
                        GameVFX.SpawnStarSparkles(this, row.transform, stR.anchoredPosition, UITheme.GoldSoft, 7, 0.65f);
                    ShowMenuToast(nowStarred ? $"Đã ghim từ khó: {spokenWord}" : $"Đã bỏ ghim: {spokenWord}");
                });
                UITheme.AttachButtonJuice(starBtnObj, 0.86f);
            }
            return;
        }

        // TAB 2: INTERACTIVE BILINGUAL FLASHCARD QUIZ
        List<PlayerProfile.VocabEntry> pool = new List<PlayerProfile.VocabEntry>(learnedEntries);
        foreach (var starter in StarterQuizBank)
        {
            if (pool.Count >= 16) break;
            bool exists = pool.Exists(e => string.Equals(e.word, starter.word, System.StringComparison.OrdinalIgnoreCase));
            if (!exists)
                pool.Add(new PlayerProfile.VocabEntry { word = starter.word, meaning = starter.meaning });
        }

        List<PlayerProfile.VocabEntry> starredEntries = PlayerProfile.GetStarredVocabEntries();
        if (quizStarredOnly && starredEntries.Count == 0)
            quizStarredOnly = false;

        List<PlayerProfile.VocabEntry> targetPool = (quizStarredOnly && starredEntries.Count > 0) ? starredEntries : pool;
        var correctEntry = targetPool[Random.Range(0, targetPool.Count)];

        var options = new List<PlayerProfile.VocabEntry> { correctEntry };
        var usedMeanings = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { correctEntry.meaning };
        int guard = 0;
        while (options.Count < 4 && guard < 80)
        {
            guard++;
            var cand = pool[Random.Range(0, pool.Count)];
            if (usedMeanings.Add(cand.meaning))
                options.Add(cand);
        }
        for (int i = options.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var tmp = options[i];
            options[i] = options[j];
            options[j] = tmp;
        }

        string statusLine = remQuiz > 0
            ? $"Còn {remQuiz}/{PlayerProfile.MaxDailyQuizRewards} lượt thưởng +{PlayerProfile.QuizCoinReward} vàng hôm nay  •  Chuỗi đúng: {vocabQuizStreak}"
            : $"Đã nhận đủ thưởng hôm nay  •  Luyện tập tự do (Chuỗi: {vocabQuizStreak})";
        TextMeshProUGUI quizStatus = UITheme.CreateText("QuizStatus", card.transform, statusLine, 22f, UITheme.TextMuted);
        RectTransform qsr = quizStatus.rectTransform;
        qsr.anchorMin = qsr.anchorMax = new Vector2(0.5f, 1f);
        qsr.anchoredPosition = new Vector2(0f, -152f);
        qsr.sizeDelta = new Vector2(760f, 36f);

        if (starredEntries.Count > 0)
        {
            Sprite fSp = UITheme.LoadProSprite(quizStarredOnly ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject fObj = UITheme.CreateImageObject("QuizFilterBtn", card.transform, fSp, Color.white, true, true);
            RectTransform fr = fObj.GetComponent<RectTransform>();
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 1f);
            fr.anchoredPosition = new Vector2(0f, -198f);
            fr.sizeDelta = new Vector2(480f, 44f);
            Button fb = fObj.AddComponent<Button>();
            fb.targetGraphic = fObj.GetComponent<Image>();
            fb.onClick.AddListener(() =>
            {
                quizStarredOnly = !quizStarredOnly;
                if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
                OpenVocabModal(true);
            });
            UITheme.AttachButtonJuice(fObj, 0.94f);
            string fLbl = quizStarredOnly
                ? $"Đang ôn: TỪ ĐÃ GHIM ({starredEntries.Count}) - chạm đổi"
                : $"Đang ôn: TẤT CẢ TỪ ({pool.Count}) - chạm ôn {starredEntries.Count} từ ghim";
            TextMeshProUGUI ft = UITheme.CreateText("Txt", fObj.transform, fLbl, 20f, quizStarredOnly ? UITheme.WoodDark : Color.white);
            UITheme.Stretch(ft.rectTransform, 6f);
        }

        Sprite flashSp = UITheme.LoadProSprite("tile_revealed") ?? UITheme.FallbackRoundedSprite;
        GameObject flashCard = UITheme.CreateImageObject("QuizWordCard", card.transform, flashSp, Color.white, true, false);
        RectTransform fcr = flashCard.GetComponent<RectTransform>();
        fcr.anchorMin = fcr.anchorMax = new Vector2(0.5f, 0.5f);
        fcr.anchoredPosition = new Vector2(0f, 198f);
        fcr.sizeDelta = new Vector2(680f, 176f);
        UITheme.AddShadow(flashCard, new Color(0.18f, 0.10f, 0.02f, 0.28f), new Vector2(0f, -8f));

        TextMeshProUGUI promptTxt = UITheme.CreateText("Prompt", flashCard.transform, "CHỌN NGHĨA ĐÚNG CỦA TỪ:", 21f, UITheme.TextMuted);
        RectTransform prt = promptTxt.rectTransform;
        prt.anchorMin = new Vector2(0f, 0.64f);
        prt.anchorMax = new Vector2(1f, 0.94f);
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        TextMeshProUGUI wordDisplay = UITheme.CreateText("WordDisplay", flashCard.transform, correctEntry.word, 60f, UITheme.WoodDark);
        RectTransform wdr = wordDisplay.rectTransform;
        wdr.anchorMin = new Vector2(0f, 0.08f);
        wdr.anchorMax = new Vector2(1f, 0.68f);
        wdr.offsetMin = new Vector2(16f, 0f);
        wdr.offsetMax = new Vector2(-88f, 0f);

        Sprite quizSpkSp = UITheme.LoadProSprite("icon_sfx_on") ?? UITheme.FallbackCircleSprite;
        GameObject spkBtnObj = UITheme.CreateImageObject("QuizSpeakBtn", flashCard.transform, quizSpkSp, Color.white, false, true);
        RectTransform skr = spkBtnObj.GetComponent<RectTransform>();
        skr.anchorMin = skr.anchorMax = new Vector2(1f, 0.5f);
        skr.anchoredPosition = new Vector2(-54f, -6f);
        skr.sizeDelta = new Vector2(68f, 68f);
        spkBtnObj.GetComponent<Image>().preserveAspect = true;
        Button spkBtn = spkBtnObj.AddComponent<Button>();
        spkBtn.targetGraphic = spkBtnObj.GetComponent<Image>();
        spkBtn.onClick.AddListener(() => WordPronouncer.Speak(correctEntry.word));
        UITheme.AttachButtonJuice(spkBtnObj, 0.90f);

        WordPronouncer.Speak(correctEntry.word, forceEvenIfAutoOff: false);

        GameObject quizModal = activeHubModal;
        bool answered = false;
        var optionImages = new Image[options.Count];
        var optionButtons = new Button[options.Count];

        for (int i = 0; i < options.Count; i++)
        {
            int idx = i;
            bool isRight = string.Equals(options[i].word, correctEntry.word, System.StringComparison.OrdinalIgnoreCase);
            float posY = 24f - i * 96f;

            Sprite optSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject optObj = UITheme.CreateImageObject($"QuizOpt_{i}", card.transform, optSp, Color.white, true, true);
            RectTransform or = optObj.GetComponent<RectTransform>();
            or.anchorMin = or.anchorMax = new Vector2(0.5f, 0.5f);
            or.anchoredPosition = new Vector2(0f, posY);
            or.sizeDelta = new Vector2(680f, 82f);
            UITheme.AddShadow(optObj, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -5f));

            Image optImg = optObj.GetComponent<Image>();
            Button optBtn = optObj.AddComponent<Button>();
            optBtn.targetGraphic = optImg;
            UITheme.AttachButtonJuice(optObj, 0.95f);

            optionImages[i] = optImg;
            optionButtons[i] = optBtn;

            TextMeshProUGUI optTxt = UITheme.CreateText("Txt", optObj.transform, options[i].meaning, 28f, Color.white);
            UITheme.Stretch(optTxt.rectTransform, 16f);

            optBtn.onClick.AddListener(() =>
            {
                if (answered) return;
                answered = true;
                for (int b = 0; b < optionButtons.Length; b++)
                    if (optionButtons[b] != null) optionButtons[b].interactable = false;

                Sprite greenSp = UITheme.LoadProSprite("btn_emerald_pill");
                Sprite redSp = UITheme.LoadProSprite("btn_coral_pill");

                if (isRight)
                {
                    vocabQuizStreak++;
                    if (greenSp != null) optImg.sprite = greenSp;
                    if (SoundManager.instance != null) SoundManager.instance.PlayCorrect();
                    GameVFX.SpawnStarSparkles(this, card.transform, or.anchoredPosition, UITheme.GoldSoft, 10, 0.9f);
                    int coin = PlayerProfile.ClaimVocabQuizReward();
                    if (coin > 0)
                    {
                        GameVFX.SpawnCoinBurst(this, optObj.transform.position, statsCoinIconRect, 5);
                        ShowMenuToast($"Chính xác! +{coin} vàng (Chuỗi {vocabQuizStreak})");
                    }
                    else
                    {
                        ShowMenuToast($"Chính xác! Chuỗi đúng {vocabQuizStreak}");
                    }
                    RefreshPlayerInfo();
                    StartCoroutine(NextQuizQuestionAfterDelay(quizModal, 0.85f));
                }
                else
                {
                    vocabQuizStreak = 0;
                    if (redSp != null) optImg.sprite = redSp;
                    for (int k = 0; k < options.Count; k++)
                    {
                        if (string.Equals(options[k].word, correctEntry.word, System.StringComparison.OrdinalIgnoreCase) && greenSp != null)
                            optionImages[k].sprite = greenSp;
                    }
                    if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
                    ShowMenuToast($"Đáp án đúng: {correctEntry.meaning}");
                    StartCoroutine(NextQuizQuestionAfterDelay(quizModal, 1.15f));
                }
            });
        }
    }

    IEnumerator NextQuizQuestionAfterDelay(GameObject quizModal, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (quizModal != null && activeHubModal == quizModal)
            OpenVocabModal(true);
    }

    void OpenPlayerProfileModal()
    {
        GameObject card;
        CreateHubModalShell("HỒ SƠ HÀNH TRÌNH", 1010f, out card);

        int stars = PlayerProfile.GetTotalStars(PlayerProfile.TotalGameLevels);
        int nextRankStars = PlayerProfile.GetNextRankStars();
        int completed = PlayerProfile.GetCompletedLevelsCount();
        int vocabCount = PlayerProfile.GetLearnedVocab().Count;
        int bestCombo = PlayerProfile.GetBestCombo();
        int bonusWords = PlayerProfile.GetTotalBonusWords();
        int quizSolved = PlayerProfile.GetTotalQuizCorrect();
        string rank = PlayerProfile.GetPlayerRankTitle();

        Sprite ribSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
        GameObject rankBanner = UITheme.CreateImageObject("RankBanner", card.transform, ribSp, Color.white, true, false);
        RectTransform rbr = rankBanner.GetComponent<RectTransform>();
        rbr.anchorMin = rbr.anchorMax = new Vector2(0.5f, 0.5f);
        rbr.anchoredPosition = new Vector2(0f, 255f);
        rbr.sizeDelta = new Vector2(620f, 86f);
        TextMeshProUGUI rankTxt = UITheme.CreateText("RankTxt", rankBanner.transform, $"DANH HIỆU: {rank.ToUpper()}", 30f, UITheme.WoodDark);
        UITheme.Stretch(rankTxt.rectTransform, 10f);

        // Rank progress bar
        GameObject track = UITheme.CreateImageObject("RankTrack", card.transform, UITheme.FallbackRoundedSprite, new Color(0.26f, 0.17f, 0.10f, 0.24f), true, false);
        RectTransform tr = track.GetComponent<RectTransform>();
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = new Vector2(0f, 178f);
        tr.sizeDelta = new Vector2(660f, 34f);

        GameObject fill = UITheme.CreateImageObject("RankFill", track.transform, UITheme.FallbackRoundedSprite, UITheme.Emerald, true, false);
        UITheme.Stretch(fill.GetComponent<RectTransform>(), 3f);
        Image fillImg = fill.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = nextRankStars > 0 ? Mathf.Clamp01((float)stars / nextRankStars) : 1f;

        TextMeshProUGUI progTxt = UITheme.CreateText("ProgTxt", card.transform, $"Tiến độ thăng cấp: {stars}/{nextRankStars} sao", 22f, UITheme.TextMuted);
        RectTransform ptr = progTxt.rectTransform;
        ptr.anchorMin = ptr.anchorMax = new Vector2(0.5f, 0.5f);
        ptr.anchoredPosition = new Vector2(0f, 140f);
        ptr.sizeDelta = new Vector2(660f, 34f);

        // 2x2 Stat Grid Cards
        CreateProfileStatCard(card.transform, new Vector2(-172f, 20f), "MÀN ĐÃ VƯỢT", $"{completed}/{PlayerProfile.TotalGameLevels}");
        CreateProfileStatCard(card.transform, new Vector2(172f, 20f), "TỔNG NGÔI SAO", $"{stars}/{PlayerProfile.TotalGameLevels * 3}");
        CreateProfileStatCard(card.transform, new Vector2(-172f, -135f), "TỪ VỰNG ĐÃ HỌC", $"{vocabCount} từ");
        CreateProfileStatCard(card.transform, new Vector2(172f, -135f), "COMBO CAO NHẤT", $"x{bestCombo}");

        TextMeshProUGUI extraTxt = UITheme.CreateText("ExtraStats", card.transform,
            $"Từ ẩn: {bonusWords}  •  Ôn tập đúng: {quizSolved}  •  Kỷ lục Vô Tận: {PlayerProfile.GetBestEndlessStreak()} màn", 22f, UITheme.TextMuted);
        RectTransform exr = extraTxt.rectTransform;
        exr.anchorMin = exr.anchorMax = new Vector2(0.5f, 0.5f);
        exr.anchoredPosition = new Vector2(0f, -238f);
        exr.sizeDelta = new Vector2(760f, 40f);

        CreateHalfSettingPill(card.transform, "GoThemesBtn", "GIAO DIỆN", "btn_sky_pill", new Vector2(-175f, -310f), OpenCoinShopModal);
        CreateHalfSettingPill(card.transform, "GoBackupBtn", "SAO LƯU / KHÔI PHỤC", "btn_emerald_pill", new Vector2(175f, -310f), OpenBackupRestoreModal);
    }

    void CreateHalfSettingPill(Transform parent, string name, string label, string spriteName, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        Sprite sp = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackRoundedSprite;
        GameObject obj = UITheme.CreateImageObject(name, parent, sp, Color.white, true, true);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(332f, 82f);
        UITheme.AddShadow(obj, new Color(0f, 0f, 0f, 0.30f), new Vector2(0f, -5f));

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = obj.GetComponent<Image>();
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(obj, 0.94f);

        TextMeshProUGUI txt = UITheme.CreateText("Txt", obj.transform, label, 24f, Color.white);
        UITheme.Stretch(txt.rectTransform, 8f);
    }

    void OpenBackupRestoreModal()
    {
        GameObject card;
        CreateHubModalShell("SAO LƯU TIẾN ĐỘ", 740f, out card);

        TextMeshProUGUI desc = UITheme.CreateText("BackupDesc", card.transform,
            "Mã sao lưu giữ màn đã mở, vàng, sao, giao diện và sổ từ vựng khi đổi thiết bị. Màn chơi dở và lượt thưởng theo ngày không có trong mã.\n\nĐể khôi phục, sao chép mã cũ rồi bấm nút bên dưới.",
            26f, UITheme.WoodDark, FontStyles.Normal);
        desc.lineSpacing = 8f;
        RectTransform dr = desc.rectTransform;
        dr.anchorMin = new Vector2(0f, 0.44f);
        dr.anchorMax = new Vector2(1f, 0.84f);
        dr.offsetMin = new Vector2(56f, 0f);
        dr.offsetMax = new Vector2(-56f, 0f);

        CreateSettingPillRow(card.transform, "CopyBackupBtn", "SAO CHÉP MÃ SAO LƯU", "btn_sky_pill", new Vector2(0f, -64f), () =>
        {
            CloudSaveBridge.BackupToClipboard();
            if (SoundManager.instance != null) SoundManager.instance.PlayCoin();
            ShowMenuToast("Đã sao chép mã sao lưu vào bộ nhớ tạm!");
        });

        CreateSettingPillRow(card.transform, "RestoreBackupBtn", "KHÔI PHỤC TỪ BỘ NHỚ TẠM", "btn_gold_ribbon",
            new Vector2(0f, -168f), ConfirmBackupRestore, darkText: true);
    }

    void ConfirmBackupRestore()
    {
        string code = GUIUtility.systemCopyBuffer;
        if (!CloudSaveBridge.TryReadSaveCode(code, out CloudSaveBridge.SaveSnapshot snapshot))
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
            ShowMenuToast("Không tìm thấy mã sao lưu hợp lệ trong bộ nhớ tạm!");
            return;
        }

        CreateHubModalShell("XÁC NHẬN KHÔI PHỤC", 540f, out GameObject card);
        TextMeshProUGUI message = UITheme.CreateText("RestoreSummary", card.transform,
            $"Mã sao lưu: {snapshot.unlockedLevel}/{PlayerProfile.TotalGameLevels} màn đã qua · {snapshot.coins} vàng.\nSố vàng và mốc màn đã mở sẽ lấy từ mã sao lưu.",
            31f, UITheme.WoodDark, FontStyles.Normal);
        message.rectTransform.sizeDelta = new Vector2(710f, 160f);
        message.rectTransform.anchoredPosition = new Vector2(0f, 55f);
        CreateSettingPillRow(card.transform, "ConfirmRestoreBtn", "KHÔI PHỤC", "btn_gold_ribbon", new Vector2(0f, -82f), () =>
        {
            CloudSaveBridge.ApplySnapshot(snapshot);
            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
            RefreshPlayerInfo();
            OpenPlayerProfileModal();
            ShowMenuToast("Đã khôi phục từ mã sao lưu.");
        }, darkText: true);
    }

    void CreateProfileStatCard(Transform parent, Vector2 pos, string title, string val)
    {
        GameObject box = UITheme.CreateImageObject("StatCard_" + title, parent, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
        RectTransform br = box.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = pos;
        br.sizeDelta = new Vector2(320f, 134f);

        TextMeshProUGUI tTxt = UITheme.CreateText("Title", box.transform, title, 21f, UITheme.TextMuted);
        RectTransform tr = tTxt.rectTransform;
        tr.anchorMin = new Vector2(0f, 0.56f);
        tr.anchorMax = new Vector2(1f, 0.92f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        TextMeshProUGUI vTxt = UITheme.CreateText("Value", box.transform, val, 36f, UITheme.WoodDark);
        RectTransform vr = vTxt.rectTransform;
        vr.anchorMin = new Vector2(0f, 0.10f);
        vr.anchorMax = new Vector2(1f, 0.60f);
        vr.offsetMin = Vector2.zero;
        vr.offsetMax = Vector2.zero;
    }

    void OpenLuckyWheelModal()
    {
        if (isSpinningWheel) return;
        GameObject card;
        CreateHubModalShell("VÒNG QUAY MAY MẮN", 980f, out card);

        Sprite wheelSp = UITheme.LoadProSprite("wheel_lucky") ?? UITheme.FallbackCircleSprite;
        GameObject wheelObj = UITheme.CreateImageObject("WheelImg", card.transform, wheelSp, Color.white, false, false);
        RectTransform wr = wheelObj.GetComponent<RectTransform>();
        wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.5f);
        wr.anchoredPosition = new Vector2(0f, 92f);
        wr.sizeDelta = new Vector2(470f, 470f);
        wheelObj.GetComponent<Image>().preserveAspect = true;
        UITheme.AddShadow(wheelObj, new Color(0f, 0f, 0f, 0.36f), new Vector2(0f, -10f));

        float sectorAngle = 360f / PlayerProfile.WheelRewards.Length;
        for (int i = 0; i < PlayerProfile.WheelRewards.Length; i++)
        {
            float angle = (i + 0.5f) * sectorAngle;
            float radians = angle * Mathf.Deg2Rad;
            TextMeshProUGUI label = UITheme.CreateText("WheelPrize", wr, PlayerProfile.WheelRewards[i].ToString(), 40f, UITheme.WoodDark);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * 150f;
            rect.sizeDelta = new Vector2(100f, 58f);
            rect.localEulerAngles = new Vector3(0f, 0f, -angle);
        }

        Sprite ptrSp = UITheme.LoadProSprite("icon_pointer");
        if (ptrSp != null)
        {
            GameObject ptrObj = UITheme.CreateImageObject("Pointer", card.transform, ptrSp, Color.white, false, false);
            RectTransform pr = ptrObj.GetComponent<RectTransform>();
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.anchoredPosition = new Vector2(0f, 336f);
            pr.sizeDelta = new Vector2(76f, 76f);
            ptrObj.GetComponent<Image>().preserveAspect = true;
        }

        TextMeshProUGUI prizeDesc = UITheme.CreateText("WheelPrizeDesc", card.transform, "Giải thưởng từ +15 đến +100 vàng!", 26f, UITheme.TextMuted);
        RectTransform pdr = prizeDesc.rectTransform;
        pdr.anchorMin = pdr.anchorMax = new Vector2(0.5f, 0.5f);
        pdr.anchoredPosition = new Vector2(0f, -172f);
        pdr.sizeDelta = new Vector2(740f, 54f);

        bool free = PlayerProfile.HasFreeSpinToday();
        int adLeft = PlayerProfile.RemainingAdSpinsToday();
        bool canSpin = free || (adLeft > 0 && AdRewardService.CanWatchRewardedAd());
        string spinLbl = free ? "QUAY MIỄN PHÍ (1/1)" : (adLeft > 0 && AdRewardService.IsAvailable ? $"XEM QC QUAY THÊM ({adLeft}/2)" : "HẾT LƯỢT HÔM NAY");

        Sprite btnSp = UITheme.LoadProSprite(canSpin ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject spinObj = UITheme.CreateImageObject("SpinBtn", card.transform, btnSp, canSpin ? Color.white : UITheme.MutedTint, true, canSpin);
        RectTransform sr = spinObj.GetComponent<RectTransform>();
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(0f, -252f);
        sr.sizeDelta = new Vector2(540f, 94f);
        UITheme.AddShadow(spinObj, new Color(0f, 0f, 0f, 0.34f), new Vector2(0f, -6f));

        Button spinBtn = spinObj.AddComponent<Button>();
        spinBtn.targetGraphic = spinObj.GetComponent<Image>();
        spinBtn.interactable = canSpin;
        TextMeshProUGUI sTxt = UITheme.CreateText("SpinTxt", spinObj.transform, spinLbl, 30f, canSpin ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(sTxt.rectTransform, 6f);

        spinBtn.onClick.AddListener(() =>
        {
            if (isSpinningWheel) return;
            if (PlayerProfile.HasFreeSpinToday())
            {
                BeginWheelSpin(true, wr, spinBtn, sTxt, prizeDesc);
            }
            else if (PlayerProfile.RemainingAdSpinsToday() > 0)
            {
                AdRewardService.ShowRewardedAd(this, "lucky_wheel", () =>
                {
                    if (this != null) BeginWheelSpin(false, wr, spinBtn, sTxt, prizeDesc);
                });
            }
        });
        UITheme.AttachButtonJuice(spinObj, 0.93f);
    }

    void BeginWheelSpin(bool free, RectTransform wheelRt, Button spinBtn, TextMeshProUGUI spinTxt, TextMeshProUGUI prizeDesc)
    {
        if (isSpinningWheel) return;
        int targetIndex = Random.Range(0, PlayerProfile.WheelRewards.Length);
        int gold = PlayerProfile.WheelRewards[targetIndex];
        if (!PlayerProfile.ClaimWheelSpin(free, gold)) return;
        StartCoroutine(SpinWheelRoutine(targetIndex, gold, wheelRt, spinBtn, spinTxt, prizeDesc));
    }

    IEnumerator SpinWheelRoutine(int targetIndex, int gold, RectTransform wheelRt, Button spinBtn, TextMeshProUGUI spinTxt, TextMeshProUGUI prizeDesc)
    {
        isSpinningWheel = true;
        if (spinBtn != null) spinBtn.interactable = false;
        if (spinTxt != null) spinTxt.text = "ĐANG QUAY...";

        float startZ = wheelRt != null ? wheelRt.localEulerAngles.z : 0f;
        float sectorAngle = 360f / PlayerProfile.WheelRewards.Length;
        float destination = (targetIndex + 0.5f) * sectorAngle;
        float targetAngle = 360f * 5f + Mathf.Repeat(destination - startZ, 360f);
        float elapsed = 0f;
        const float duration = 3.2f;
        int prevStep = Mathf.FloorToInt(startZ / 45f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3.2f);
            float curZ = Mathf.Lerp(startZ, startZ + targetAngle, easeOut);
            if (wheelRt != null)
                wheelRt.localEulerAngles = new Vector3(0f, 0f, curZ);

            int curStep = Mathf.FloorToInt(curZ / 45f);
            if (curStep != prevStep)
            {
                prevStep = curStep;
                if (SoundManager.instance != null) SoundManager.instance.PlayWheelTick();
            }
            yield return null;
        }

        if (wheelRt != null)
            wheelRt.localEulerAngles = new Vector3(0f, 0f, startZ + targetAngle);

        if (SoundManager.instance != null) SoundManager.instance.PlayWin();
        if (wheelRt != null) GameVFX.SpawnCoinBurst(this, wheelRt.position, statsCoinIconRect, 8);
        if (gold >= 60 && mainCanvas != null)
            GameVFX.SpawnConfettiBurst(this, mainCanvas.transform, 42);
        RefreshPlayerInfo();
        if (prizeDesc != null) prizeDesc.text = $"<color=#C67C00>CHÚC MỪNG! BẠN TRÚNG +{gold} VÀNG!</color>";
        ShowMenuToast($"Vòng quay may mắn: +{gold} vàng!");

        int adLeft = PlayerProfile.RemainingAdSpinsToday();
        bool canSpinAgain = adLeft > 0 && AdRewardService.CanWatchRewardedAd();
        if (spinBtn != null) spinBtn.interactable = canSpinAgain;
        if (spinTxt != null) spinTxt.text = canSpinAgain ? $"XEM QC QUAY THÊM ({adLeft}/2)" : "HẾT LƯỢT HÔM NAY";
        isSpinningWheel = false;
    }

    void OpenQuestsAndAchievementsModal(bool showQuestsFirst)
    {
        GameObject card;
        CreateHubModalShell(showQuestsFirst ? "NHIỆM VỤ HẰNG NGÀY" : "THÀNH TỰU HÀNH TRÌNH", 1060f, out card);

        Sprite qSp = UITheme.LoadProSprite(showQuestsFirst ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite aSp = UITheme.LoadProSprite(!showQuestsFirst ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;

        GameObject qTab = UITheme.CreateImageObject("TabQuests", card.transform, qSp, Color.white, true, true);
        RectTransform qtr = qTab.GetComponent<RectTransform>();
        qtr.anchorMin = qtr.anchorMax = new Vector2(0.5f, 1f);
        qtr.anchoredPosition = new Vector2(-195f, -96f);
        qtr.sizeDelta = new Vector2(360f, 68f);
        Button qb = qTab.AddComponent<Button>();
        qb.targetGraphic = qTab.GetComponent<Image>();
        qb.onClick.AddListener(() => OpenQuestsAndAchievementsModal(true));
        TextMeshProUGUI qtl = UITheme.CreateText("Txt", qTab.transform, "NHIỆM VỤ NGÀY", 24f, showQuestsFirst ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(qtl.rectTransform, 4f);

        GameObject aTab = UITheme.CreateImageObject("TabAch", card.transform, aSp, Color.white, true, true);
        RectTransform atr = aTab.GetComponent<RectTransform>();
        atr.anchorMin = atr.anchorMax = new Vector2(0.5f, 1f);
        atr.anchoredPosition = new Vector2(195f, -96f);
        atr.sizeDelta = new Vector2(360f, 68f);
        Button ab = aTab.AddComponent<Button>();
        ab.targetGraphic = aTab.GetComponent<Image>();
        ab.onClick.AddListener(() => OpenQuestsAndAchievementsModal(false));
        TextMeshProUGUI atl = UITheme.CreateText("Txt", aTab.transform, "THÀNH TỰU", 24f, !showQuestsFirst ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(atl.rectTransform, 4f);

        GameObject content;
        RectTransform cRect = CreateModalScrollArea(card.transform, 146f, 148f, out content);

        const float rowH = 128f;
        const float gap = 14f;
        int count = showQuestsFirst ? PlayerProfile.DailyQuests.Length : PlayerProfile.Achievements.Length;
        cRect.sizeDelta = new Vector2(0f, count * (rowH + gap) + 28f);

        for (int i = 0; i < count; i++)
        {
            string title;
            string desc;
            int target;
            int progress;
            int reward;
            bool claimed;
            string idOrIdx;

            if (showQuestsFirst)
            {
                var q = PlayerProfile.DailyQuests[i];
                title = q.title;
                desc = "Làm mới mỗi ngày";
                target = q.target;
                progress = Mathf.Min(PlayerProfile.GetDailyQuestProgress(i), target);
                reward = q.rewardCoins;
                claimed = PlayerProfile.IsDailyQuestClaimed(i);
                idOrIdx = i.ToString();
            }
            else
            {
                var ach = PlayerProfile.Achievements[i];
                title = ach.title;
                desc = ach.desc;
                target = ach.target;
                progress = Mathf.Min(ach.progressGetter(), target);
                reward = ach.rewardCoins;
                claimed = PlayerProfile.IsAchievementClaimed(ach.id);
                idOrIdx = ach.id;
            }

            bool ready = !claimed && progress >= target;

            GameObject row = UITheme.CreateImageObject($"Row_{i}", content.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.88f), sliced: true, raycastTarget: false);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0f, 1f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.pivot = new Vector2(0.5f, 1f);
            rr.anchoredPosition = new Vector2(0f, -i * (rowH + gap));
            rr.sizeDelta = new Vector2(0f, rowH);

            TextMeshProUGUI tTxt = UITheme.CreateText("Title", row.transform, $"{title}  ({progress}/{target})", 25f, UITheme.WoodDark);
            tTxt.alignment = TextAlignmentOptions.MidlineLeft;
            tTxt.enableAutoSizing = true;
            tTxt.fontSizeMin = 19f;
            tTxt.fontSizeMax = 25f;
            RectTransform tr = tTxt.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.50f);
            tr.anchorMax = new Vector2(0.68f, 0.94f);
            tr.offsetMin = new Vector2(22f, 0f);
            tr.offsetMax = new Vector2(-8f, 0f);

            TextMeshProUGUI dTxt = UITheme.CreateText("Desc", row.transform, desc, 22f, UITheme.TextMuted, FontStyles.Normal);
            dTxt.alignment = TextAlignmentOptions.MidlineLeft;
            dTxt.enableAutoSizing = true;
            dTxt.fontSizeMin = 17f;
            dTxt.fontSizeMax = 22f;
            RectTransform dr = dTxt.rectTransform;
            dr.anchorMin = new Vector2(0f, 0.08f);
            dr.anchorMax = new Vector2(0.68f, 0.50f);
            dr.offsetMin = new Vector2(22f, 0f);
            dr.offsetMax = new Vector2(-8f, 0f);

            string btnSprite = ready ? "btn_gold_ribbon" : (claimed ? "btn_emerald_pill" : "panel_glass_header");
            Sprite bSp = UITheme.LoadProSprite(btnSprite) ?? UITheme.FallbackRoundedSprite;
            GameObject btnObj = UITheme.CreateImageObject("ClaimBtn", row.transform, bSp, claimed ? new Color(1f, 1f, 1f, 0.75f) : Color.white, sliced: true, raycastTarget: ready);
            RectTransform br = btnObj.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f);
            br.anchoredPosition = new Vector2(-124f, 0f);
            br.sizeDelta = new Vector2(210f, 72f);

            if (ready)
            {
                int qIdx = i;
                bool isQuest = showQuestsFirst;
                string achId = idOrIdx;
                Button b = btnObj.AddComponent<Button>();
                b.targetGraphic = btnObj.GetComponent<Image>();
                b.onClick.AddListener(() =>
                {
                    int gold = isQuest ? PlayerProfile.ClaimDailyQuest(qIdx) : PlayerProfile.ClaimAchievement(achId);
                    if (gold > 0)
                    {
                        if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                        GameVFX.SpawnCoinBurst(this, btnObj.transform.position, statsCoinIconRect, 6);
                        RefreshPlayerInfo();
                        ShowMenuToast($"Nhận thưởng +{gold} vàng!");
                        OpenQuestsAndAchievementsModal(isQuest);
                    }
                });
                UITheme.AttachButtonJuice(btnObj, 0.92f);
            }

            string btnLbl = claimed ? "ĐÃ NHẬN" : (ready ? $"NHẬN +{reward}" : $"+{reward} vàng");
            TextMeshProUGUI bt = UITheme.CreateText("BtnTxt", btnObj.transform, btnLbl, 23f, ready ? UITheme.WoodDark : Color.white);
            UITheme.Stretch(bt.rectTransform, 6f);
        }
    }

    void Update()
    {
        if (GameInput.IsBackPressedThisFrame())
            HandleAndroidBack();
    }

    void HandleAndroidBack()
    {
        if (resetConfirmPopup != null && resetConfirmPopup.activeSelf)
        {
            CancelReset();
            return;
        }
        if (activeHubModal != null)
        {
            CloseActiveHubModal();
            return;
        }
        OpenExitConfirmModal();
    }

    void OpenSettingsModal()
    {
        GameObject card;
        CreateHubModalShell("CÀI ĐẶT", 1160f, out card);

        // Hàng 4 nút tròn điều khiển Nhạc nền / Âm thanh / Phát âm / Rung phản hồi
        bgmToggleImg = CreateSettingCircleToggle(card.transform, "SettingBGM", new Vector2(-270f, 355f), "Nhạc nền", ToggleMenuBGM, 112f);
        sfxToggleImg = CreateSettingCircleToggle(card.transform, "SettingSFX", new Vector2(-90f, 355f), "Âm thanh", ToggleMenuSFX, 112f);
        pronounceToggleImg = CreateSettingCircleToggle(card.transform, "SettingPronounce", new Vector2(90f, 355f), "Phát âm", ToggleMenuPronounce, 112f);
        hapticToggleImg = CreateSettingCircleToggle(card.transform, "SettingHaptic", new Vector2(270f, 355f), "Rung", ToggleMenuHaptics, 112f);
        RefreshAudioButtons();

        // Hai thanh trượt Âm lượng Nhạc nền & Hiệu ứng
        float bgmVol = SoundManager.instance != null ? SoundManager.instance.BgmVolume : PlayerPrefs.GetFloat(SoundManager.KeyBgmVolume, 0.55f);
        float sfxVol = SoundManager.instance != null ? SoundManager.instance.SfxVolume : PlayerPrefs.GetFloat(SoundManager.KeySfxVolume, 0.85f);
        CreateVolumeSliderRow(card.transform, "BgmVolRow", "Âm lượng Nhạc", new Vector2(0f, 188f), bgmVol, v =>
        {
            if (SoundManager.instance != null) SoundManager.instance.SetBgmVolume(v);
        });
        CreateVolumeSliderRow(card.transform, "SfxVolRow", "Âm lượng Hiệu ứng", new Vector2(0f, 118f), sfxVol, v =>
        {
            if (SoundManager.instance != null) SoundManager.instance.SetSfxVolume(v);
        });

        // Các hàng tùy chọn chuẩn game phát hành CH Play
        CreateSettingPillRow(card.transform, "RowHowTo", "HƯỚNG DẪN CHƠI", "btn_sky_pill", new Vector2(0f, 20f), OpenHowToPlayModal);
        CreateSettingPillRow(card.transform, "RowPrivacy", "CHÍNH SÁCH QUYỀN RIÊNG TƯ", "btn_emerald_pill", new Vector2(0f, -80f), OpenPrivacyPolicyModal);
        CreateSettingPillRow(card.transform, "RowReset", "ĐẶT LẠI TOÀN BỘ DỮ LIỆU", "btn_coral_pill", new Vector2(0f, -180f), () =>
        {
            CloseActiveHubModal();
            ShowResetPopup();
        });

        TextMeshProUGUI ver = UITheme.CreateText("VersionLabel", card.transform, $"Phiên bản {Application.version}  •  80 Màn  •  8 Chương  •  {Application.identifier}", 21f, UITheme.TextMuted, FontStyles.Normal);
        RectTransform vr = ver.rectTransform;
        vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 0f);
        vr.anchoredPosition = new Vector2(0f, 146f);
        vr.sizeDelta = new Vector2(820f, 36f);
    }

    void CreateVolumeSliderRow(Transform parent, string name, string label, Vector2 pos, float initialVal, UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rr = row.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
        rr.anchoredPosition = pos;
        rr.sizeDelta = new Vector2(720f, 54f);

        TextMeshProUGUI lbl = UITheme.CreateText("Lbl", row.transform, label, 24f, UITheme.WoodDark);
        lbl.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform lr = lbl.rectTransform;
        lr.anchorMin = new Vector2(0f, 0f);
        lr.anchorMax = new Vector2(0.42f, 1f);
        lr.offsetMin = Vector2.zero;
        lr.offsetMax = Vector2.zero;

        GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform sr = sliderObj.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.44f, 0.25f);
        sr.anchorMax = new Vector2(1f, 0.75f);
        sr.offsetMin = Vector2.zero;
        sr.offsetMax = Vector2.zero;

        GameObject bg = UITheme.CreateImageObject("Background", sliderObj.transform, UITheme.FallbackRoundedSprite, new Color(0.24f, 0.16f, 0.10f, 0.28f), true, true);
        UITheme.Stretch(bg.GetComponent<RectTransform>());

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        UITheme.Stretch(fillArea.GetComponent<RectTransform>(), 4f);
        GameObject fill = UITheme.CreateImageObject("Fill", fillArea.transform, UITheme.FallbackRoundedSprite, UITheme.Emerald, true, false);
        UITheme.Stretch(fill.GetComponent<RectTransform>());

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObj.transform, false);
        UITheme.Stretch(handleArea.GetComponent<RectTransform>(), 6f);
        Sprite handleSp = UITheme.LoadProSprite("letter_node_idle") ?? UITheme.FallbackCircleSprite;
        GameObject handle = UITheme.CreateImageObject("Handle", handleArea.transform, handleSp, Color.white, false, true);
        RectTransform hr = handle.GetComponent<RectTransform>();
        hr.sizeDelta = new Vector2(44f, 44f);
        handle.GetComponent<Image>().preserveAspect = true;

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hr;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.SetValueWithoutNotify(Mathf.Clamp01(initialVal));
        slider.onValueChanged.AddListener(onChanged);
    }

    Image CreateSettingCircleToggle(Transform parent, string name, Vector2 pos, string caption, UnityEngine.Events.UnityAction onClick, float size = 126f)
    {
        GameObject obj = UITheme.CreateImageObject(name, parent, UITheme.FallbackCircleSprite, Color.white, sliced: false, raycastTarget: true);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
        Image img = obj.GetComponent<Image>();
        img.preserveAspect = true;
        UITheme.AddShadow(obj, new Color(0.10f, 0.05f, 0.02f, 0.36f), new Vector2(0f, -6f));

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(obj, 0.90f);

        TextMeshProUGUI lbl = UITheme.CreateText("Caption", obj.transform, caption, 26f, UITheme.WoodDark);
        RectTransform lr = lbl.rectTransform;
        lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0f);
        lr.pivot = new Vector2(0.5f, 1f);
        lr.anchoredPosition = new Vector2(0f, -8f);
        lr.sizeDelta = new Vector2(200f, 40f);
        return img;
    }

    void CreateSettingPillRow(Transform parent, string name, string label, string spriteName, Vector2 pos, UnityEngine.Events.UnityAction onClick, bool darkText = false)
    {
        Sprite sp = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackRoundedSprite;
        GameObject obj = UITheme.CreateImageObject(name, parent, sp, Color.white, sliced: true, raycastTarget: true);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(680f, 84f);
        UITheme.AddShadow(obj, new Color(0f, 0f, 0f, 0.32f), new Vector2(0f, -5f));

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = obj.GetComponent<Image>();
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(obj, 0.94f);

        TextMeshProUGUI txt = UITheme.CreateText("Txt", obj.transform, label, 28f, darkText ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(txt.rectTransform, 10f);
    }

    void OpenCoinShopModal() => OpenCoinShopModal(false);

    void OpenCoinShopModal(bool showTrailsTab)
    {
        GameObject card;
        CreateHubModalShell("CỬA HÀNG & GIAO DIỆN", 1080f, out card);

        int coins = PlayerProfile.GetCoins();
        string adInfo = AdRewardService.IsAvailable
            ? $"   •   Quảng cáo còn: {AdRewardService.RemainingDailyAds()}/{AdRewardService.MaxDailyAds}" : "";
        TextMeshProUGUI info = UITheme.CreateText("ShopInfo", card.transform,
            $"Số dư: <b><color=#C67C00>{coins} vàng</color></b>{adInfo}",
            27f, UITheme.WoodDark);
        RectTransform ir = info.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f);
        ir.anchoredPosition = new Vector2(0f, -92f);
        ir.sizeDelta = new Vector2(820f, 48f);

        bool canAd = AdRewardService.CanWatchRewardedAd();
        if (AdRewardService.IsAvailable)
            CreateSettingPillRow(card.transform, "ShopAdBtn", canAd ? "XEM QUẢNG CÁO (+50 VÀNG)" : "HẾT LƯỢT QUẢNG CÁO HÔM NAY", canAd ? "btn_gold_ribbon" : "panel_glass_header", new Vector2(0f, 348f), () =>
        {
            if (!AdRewardService.CanWatchRewardedAd())
            {
                ShowMenuToast("Bạn đã nhận hết 8 lượt quảng cáo hôm nay!");
                return;
            }
            AdRewardService.ShowRewardedAd(this, "menu_shop", () =>
            {
                PlayerProfile.AddCoins(50);
                if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                RefreshPlayerInfo();
                ShowMenuToast("Nhận thưởng +50 vàng!");
                OpenCoinShopModal(showTrailsTab);
            });
        }, darkText: canAd);

        Sprite themeTabSp = UITheme.LoadProSprite(!showTrailsTab ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite trailTabSp = UITheme.LoadProSprite(showTrailsTab ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;

        GameObject tTab = UITheme.CreateImageObject("TabThemes", card.transform, themeTabSp, Color.white, true, true);
        RectTransform ttrTab = tTab.GetComponent<RectTransform>();
        ttrTab.anchorMin = ttrTab.anchorMax = new Vector2(0.5f, 1f);
        ttrTab.anchoredPosition = new Vector2(-195f, -282f);
        ttrTab.sizeDelta = new Vector2(360f, 64f);
        Button tb = tTab.AddComponent<Button>();
        tb.targetGraphic = tTab.GetComponent<Image>();
        tb.onClick.AddListener(() => OpenCoinShopModal(false));
        UITheme.AttachButtonJuice(tTab, 0.94f);
        TextMeshProUGUI ttl = UITheme.CreateText("Txt", tTab.transform, "GIAO DIỆN BẢNG", 23f, !showTrailsTab ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(ttl.rectTransform, 4f);

        GameObject trTab = UITheme.CreateImageObject("TabTrails", card.transform, trailTabSp, Color.white, true, true);
        RectTransform trrTab = trTab.GetComponent<RectTransform>();
        trrTab.anchorMin = trrTab.anchorMax = new Vector2(0.5f, 1f);
        trrTab.anchoredPosition = new Vector2(195f, -282f);
        trrTab.sizeDelta = new Vector2(360f, 64f);
        Button trb = trTab.AddComponent<Button>();
        trb.targetGraphic = trTab.GetComponent<Image>();
        trb.onClick.AddListener(() => OpenCoinShopModal(true));
        UITheme.AttachButtonJuice(trTab, 0.94f);
        TextMeshProUGUI trtl = UITheme.CreateText("Txt", trTab.transform, "VỆT KÉO CHỮ", 23f, showTrailsTab ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(trtl.rectTransform, 4f);

        if (!showTrailsTab)
        {
            int equipped = PlayerProfile.GetEquippedTheme();
            for (int t = 0; t < PlayerProfile.Themes.Length; t++)
            {
                var th = PlayerProfile.Themes[t];
                bool unlocked = PlayerProfile.IsThemeUnlocked(t);
                bool isEquipped = (t == equipped);
                float yPos = 132f - t * 116f;

                GameObject row = UITheme.CreateImageObject($"ThemeRow_{t}", card.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
                RectTransform rr = row.GetComponent<RectTransform>();
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
                rr.anchoredPosition = new Vector2(0f, yPos);
                rr.sizeDelta = new Vector2(790f, 104f);

                GameObject swatch = UITheme.CreateImageObject("Swatch", row.transform, UITheme.FallbackCircleSprite, th.lineStart, false, false);
                RectTransform swr = swatch.GetComponent<RectTransform>();
                swr.anchorMin = swr.anchorMax = new Vector2(0f, 0.5f);
                swr.anchoredPosition = new Vector2(46f, 0f);
                swr.sizeDelta = new Vector2(54f, 54f);

                TextMeshProUGUI tTitle = UITheme.CreateText("Title", row.transform, th.name, 26f, UITheme.WoodDark);
                tTitle.alignment = TextAlignmentOptions.MidlineLeft;
                RectTransform ttr = tTitle.rectTransform;
                ttr.anchorMin = new Vector2(0f, 0.48f);
                ttr.anchorMax = new Vector2(0.66f, 0.92f);
                ttr.offsetMin = new Vector2(90f, 0f);
                ttr.offsetMax = Vector2.zero;

                TextMeshProUGUI tDesc = UITheme.CreateText("Desc", row.transform, th.desc, 22f, UITheme.TextMuted, FontStyles.Normal);
                tDesc.alignment = TextAlignmentOptions.MidlineLeft;
                RectTransform tdr = tDesc.rectTransform;
                tdr.anchorMin = new Vector2(0f, 0.08f);
                tdr.anchorMax = new Vector2(0.66f, 0.48f);
                tdr.offsetMin = new Vector2(90f, 0f);
                tdr.offsetMax = Vector2.zero;

                string btnSp = isEquipped ? "btn_emerald_pill" : (unlocked ? "btn_sky_pill" : "btn_gold_ribbon");
                string btnTxt = isEquipped ? "ĐANG DÙNG" : (unlocked ? "TRANG BỊ" : $"MUA {th.price}");
                Sprite sp = UITheme.LoadProSprite(btnSp) ?? UITheme.FallbackRoundedSprite;
                GameObject btnObj = UITheme.CreateImageObject("ThemeBtn", row.transform, sp, Color.white, true, !isEquipped);
                RectTransform br = btnObj.GetComponent<RectTransform>();
                br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f);
                br.anchoredPosition = new Vector2(-120f, 0f);
                br.sizeDelta = new Vector2(204f, 70f);

                if (!isEquipped)
                {
                    int themeIdx = t;
                    Button b = btnObj.AddComponent<Button>();
                    b.targetGraphic = btnObj.GetComponent<Image>();
                    b.onClick.AddListener(() =>
                    {
                        if (PlayerProfile.IsThemeUnlocked(themeIdx))
                        {
                            PlayerProfile.EquipTheme(themeIdx);
                            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
                            ShowMenuToast($"Đã trang bị: {th.name}");
                            OpenCoinShopModal(false);
                        }
                        else if (PlayerProfile.PurchaseTheme(themeIdx))
                        {
                            if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                            RefreshPlayerInfo();
                            ShowMenuToast($"Đã mua và trang bị {th.name}!");
                            OpenCoinShopModal(false);
                        }
                        else
                        {
                            if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
                            ShowMenuToast($"Cần {th.price} vàng để mở khóa giao diện này!");
                        }
                    });
                    UITheme.AttachButtonJuice(btnObj, 0.92f);
                }

                TextMeshProUGUI bt = UITheme.CreateText("Txt", btnObj.transform, btnTxt, 23f, !unlocked ? UITheme.WoodDark : Color.white);
                UITheme.Stretch(bt.rectTransform, 6f);
            }
            return;
        }

        int equippedTrail = PlayerProfile.GetEquippedTrail();
        for (int t = 0; t < PlayerProfile.SwipeTrails.Length; t++)
        {
            var tr = PlayerProfile.SwipeTrails[t];
            bool unlocked = PlayerProfile.IsTrailUnlocked(t);
            bool isEquipped = (t == equippedTrail);
            float yPos = 132f - t * 116f;

            GameObject row = UITheme.CreateImageObject($"TrailRow_{t}", card.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
            rr.anchoredPosition = new Vector2(0f, yPos);
            rr.sizeDelta = new Vector2(790f, 104f);

            GameObject swatch = UITheme.CreateImageObject("TrailSwatch", row.transform, UITheme.StarSparkSprite ?? UITheme.FallbackCircleSprite, tr.startColor, false, false);
            RectTransform swr = swatch.GetComponent<RectTransform>();
            swr.anchorMin = swr.anchorMax = new Vector2(0f, 0.5f);
            swr.anchoredPosition = new Vector2(46f, 0f);
            swr.sizeDelta = new Vector2(56f, 56f);

            TextMeshProUGUI tTitle = UITheme.CreateText("Title", row.transform, tr.name, 26f, UITheme.WoodDark);
            tTitle.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform ttr = tTitle.rectTransform;
            ttr.anchorMin = new Vector2(0f, 0.48f);
            ttr.anchorMax = new Vector2(0.66f, 0.92f);
            ttr.offsetMin = new Vector2(90f, 0f);
            ttr.offsetMax = Vector2.zero;

            TextMeshProUGUI tDesc = UITheme.CreateText("Desc", row.transform, tr.desc, 22f, UITheme.TextMuted, FontStyles.Normal);
            tDesc.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform tdr = tDesc.rectTransform;
            tdr.anchorMin = new Vector2(0f, 0.08f);
            tdr.anchorMax = new Vector2(0.66f, 0.48f);
            tdr.offsetMin = new Vector2(90f, 0f);
            tdr.offsetMax = Vector2.zero;

            string btnSp = isEquipped ? "btn_emerald_pill" : (unlocked ? "btn_sky_pill" : "btn_gold_ribbon");
            string btnTxt = isEquipped ? "ĐANG DÙNG" : (unlocked ? "TRANG BỊ" : $"MUA {tr.price}");
            Sprite sp = UITheme.LoadProSprite(btnSp) ?? UITheme.FallbackRoundedSprite;
            GameObject btnObj = UITheme.CreateImageObject("TrailBtn", row.transform, sp, Color.white, true, !isEquipped);
            RectTransform br = btnObj.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f);
            br.anchoredPosition = new Vector2(-120f, 0f);
            br.sizeDelta = new Vector2(204f, 70f);

            if (!isEquipped)
            {
                int trailIdx = t;
                Button b = btnObj.AddComponent<Button>();
                b.targetGraphic = btnObj.GetComponent<Image>();
                b.onClick.AddListener(() =>
                {
                    if (PlayerProfile.IsTrailUnlocked(trailIdx))
                    {
                        PlayerProfile.EquipTrail(trailIdx);
                        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
                        ShowMenuToast($"Đã trang bị vệt kéo: {tr.name}");
                        OpenCoinShopModal(true);
                    }
                    else if (PlayerProfile.PurchaseTrail(trailIdx))
                    {
                        if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                        RefreshPlayerInfo();
                        ShowMenuToast($"Đã mở khóa vệt kéo {tr.name}!");
                        OpenCoinShopModal(true);
                    }
                    else
                    {
                        if (SoundManager.instance != null) SoundManager.instance.PlayWrong();
                        ShowMenuToast($"Cần {tr.price} vàng để mở khóa vệt kéo này!");
                    }
                });
                UITheme.AttachButtonJuice(btnObj, 0.92f);
            }

            TextMeshProUGUI bt = UITheme.CreateText("Txt", btnObj.transform, btnTxt, 23f, !unlocked ? UITheme.WoodDark : Color.white);
            UITheme.Stretch(bt.rectTransform, 6f);
        }
    }

    void OpenHowToPlayModal()
    {
        GameObject card;
        CreateHubModalShell("HƯỚNG DẪN CHƠI", 940f, out card);

        TextMeshProUGUI body = UITheme.CreateText("GuideBody", card.transform,
            "<b>1. Nối chữ cái:</b> Vuốt nối liền các chữ trên vòng tròn để tạo từ tiếng Anh hợp lệ.\n\n" +
            "<b>2. Vuốt ngược thông minh:</b> Kéo lùi lại chữ trước đó nếu lỡ tay nối nhầm.\n\n" +
            "<b>3. Công cụ hỗ trợ:</b>\n" +
            "  • <b>Gợi ý (25 vàng):</b> Mở 1 ô chữ ngẫu nhiên.\n" +
            "  • <b>Chỉ định (35 vàng):</b> Chạm chọn đúng ô bạn muốn mở.\n" +
            "  • <b>Tên Lửa (60 vàng):</b> Mở trọn vẹn cả 1 từ.\n\n" +
            "<b>4. Từ Ẩn & Tra từ:</b> Từ hợp lệ ngoài bảng nhận +5 vàng. Chạm vào bất kỳ từ đã mở trên bảng để xem lại nghĩa tiếng Việt!",
            26f, UITheme.WoodDark, FontStyles.Normal);
        body.alignment = TextAlignmentOptions.TopLeft;
        body.lineSpacing = 8f;
        RectTransform br = body.rectTransform;
        br.anchorMin = new Vector2(0f, 0.18f);
        br.anchorMax = new Vector2(1f, 0.86f);
        br.offsetMin = new Vector2(56f, 0f);
        br.offsetMax = new Vector2(-56f, 0f);
    }

    void OpenPrivacyPolicyModal()
    {
        GameObject card;
        CreateHubModalShell("QUYỀN RIÊNG TƯ", 880f, out card);

        TextMeshProUGUI body = UITheme.CreateText("PrivacyBody", card.transform,
            "<b>Nối Chữ Phiêu Lưu</b> tôn trọng quyền riêng tư của bạn.\n\n" +
            "• Trò chơi hoạt động ngoại tuyến (offline) và <b>không thu thập hay bán</b> thông tin cá nhân (tên, email, số điện thoại, vị trí).\n\n" +
            "• Toàn bộ tiến độ màn chơi, vàng, sao, Sổ Tay Từ Vựng và tùy chọn âm thanh/rung chỉ được lưu cục bộ trên máy của bạn.\n\n" +
            "• Bạn có thể xóa sạch toàn bộ dữ liệu bất kỳ lúc nào tại <b>Cài Đặt > Đặt Lại Toàn Bộ Dữ Liệu</b>.",
            27f, UITheme.WoodDark, FontStyles.Normal);
        body.alignment = TextAlignmentOptions.TopLeft;
        body.lineSpacing = 8f;
        RectTransform br = body.rectTransform;
        br.anchorMin = new Vector2(0f, 0.20f);
        br.anchorMax = new Vector2(1f, 0.85f);
        br.offsetMin = new Vector2(56f, 0f);
        br.offsetMax = new Vector2(-56f, 0f);
    }

    void OpenExitConfirmModal()
    {
        GameObject card;
        CreateHubModalShell("THOÁT TRÒ CHƠI?", 540f, out card);

        TextMeshProUGUI msg = UITheme.CreateText("ExitMsg", card.transform, "Bạn có chắc muốn thoát khỏi\nNối Chữ Phiêu Lưu không?", 31f, UITheme.WoodDark, FontStyles.Normal);
        RectTransform mr = msg.rectTransform;
        mr.anchorMin = new Vector2(0f, 0.44f);
        mr.anchorMax = new Vector2(1f, 0.80f);
        mr.offsetMin = new Vector2(48f, 0f);
        mr.offsetMax = new Vector2(-48f, 0f);

        CreateSettingPillRow(card.transform, "ConfirmExitBtn", "THOÁT NGAY", "btn_coral_pill", new Vector2(0f, -44f), QuitGame);
    }

    void ToggleMenuPronounce()
    {
        bool next = !WordPronouncer.IsEnabled;
        WordPronouncer.IsEnabled = next;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        RefreshAudioButtons();
        if (next)
            WordPronouncer.Speak("Hello", true);
        ShowMenuToast(next ? "Đã bật tự động phát âm từ vựng" : "Đã tắt tự động phát âm (vẫn bấm loa nghe tay được)");
    }

    void ToggleMenuHaptics()
    {
        MobileHaptics.Toggle();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        RefreshAudioButtons();
    }

    void ToggleMenuBGM()
    {
        if (SoundManager.instance != null)
        {
            SoundManager.instance.ToggleBGM();
            SoundManager.instance.PlaySelect();
        }
        RefreshAudioButtons();
    }

    void ToggleMenuSFX()
    {
        if (SoundManager.instance != null)
        {
            SoundManager.instance.ToggleSFX();
            SoundManager.instance.PlaySelect();
        }
        RefreshAudioButtons();
    }

    void RefreshAudioButtons()
    {
        bool bgmMuted = SoundManager.instance != null ? SoundManager.instance.isBgmMuted : PlayerPrefs.GetInt("IsBgmMuted", 0) == 1;
        bool sfxMuted = SoundManager.instance != null ? SoundManager.instance.isSfxMuted : PlayerPrefs.GetInt("IsSfxMuted", 0) == 1;

        if (bgmToggleImg != null)
        {
            Sprite onSp = UITheme.LoadProSprite("btn_circle_music_on");
            Sprite offSp = UITheme.LoadProSprite("btn_circle_music_off");
            if (onSp != null && offSp != null)
            {
                bgmToggleImg.sprite = bgmMuted ? offSp : onSp;
                bgmToggleImg.color = Color.white;
            }
        }

        if (sfxToggleImg != null)
        {
            Sprite onSp = UITheme.LoadProSprite("icon_sfx_on");
            Sprite offSp = UITheme.LoadProSprite("icon_sfx_off");
            if (onSp != null && offSp != null)
            {
                sfxToggleImg.sprite = sfxMuted ? offSp : onSp;
                sfxToggleImg.color = Color.white;
            }
        }

        if (hapticToggleImg != null)
        {
            Sprite onSp = UITheme.LoadProSprite("icon_haptic_on");
            Sprite offSp = UITheme.LoadProSprite("icon_haptic_off");
            if (onSp != null && offSp != null)
            {
                hapticToggleImg.sprite = MobileHaptics.IsEnabled ? onSp : offSp;
                hapticToggleImg.color = Color.white;
            }
        }

        if (pronounceToggleImg != null)
        {
            Sprite bookSp = UITheme.LoadProSprite("btn_circle_book");
            if (bookSp != null) pronounceToggleImg.sprite = bookSp;
            pronounceToggleImg.color = WordPronouncer.IsEnabled ? Color.white : UITheme.MutedTint;
        }
    }

    void PolishResetConfirmPopup()
    {
        if (resetConfirmPopup == null) return;

        if (mainCanvas.transform.Find("ResetBackdrop") == null)
        {
            resetBackdrop = UITheme.CreateImageObject("ResetBackdrop", mainCanvas.transform, null, UITheme.BackdropDim, sliced: false, raycastTarget: true);
            UITheme.Stretch(resetBackdrop.GetComponent<RectTransform>());
            Button backdropBtn = resetBackdrop.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CancelReset);
            resetBackdrop.SetActive(false);
        }

        RectTransform popupRect = resetConfirmPopup.GetComponent<RectTransform>();
        if (popupRect != null)
        {
            popupRect.anchorMin = popupRect.anchorMax = new Vector2(0.5f, 0.5f);
            popupRect.pivot = new Vector2(0.5f, 0.5f);
            popupRect.anchoredPosition = Vector2.zero;
            popupRect.sizeDelta = new Vector2(880f, 640f);
            popupRect.localScale = Vector3.one;
        }

        Image popupImg = resetConfirmPopup.GetComponent<Image>();
        if (popupImg != null)
        {
            popupImg.sprite = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
            popupImg.type = Image.Type.Sliced;
            popupImg.preserveAspect = false;
            popupImg.color = Color.white;
        }
        UITheme.AddShadow(resetConfirmPopup, new Color(0f, 0f, 0f, 0.52f), new Vector2(0f, -14f));

        if (popupRect.Find("ResetRibbon") == null)
        {
            Sprite coralSp = UITheme.LoadProSprite("btn_coral_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject ribbon = UITheme.CreateImageObject("ResetRibbon", popupRect, coralSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform rRect = ribbon.GetComponent<RectTransform>();
            rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 1f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(0f, -6f);
            rRect.sizeDelta = new Vector2(460f, 96f);
            UITheme.AddShadow(ribbon, new Color(0.24f, 0.05f, 0.03f, 0.45f), new Vector2(0f, -6f));

            TextMeshProUGUI rTxt = UITheme.CreateText("RibbonTxt", ribbon.transform, "CẢNH BÁO!", 42f, Color.white);
            UITheme.Stretch(rTxt.rectTransform, 8f);
            UITheme.AddShadow(rTxt.gameObject, new Color(0.28f, 0.04f, 0.02f, 0.8f), new Vector2(2f, -3f));

            TextMeshProUGUI msgTxt = UITheme.CreateText(
                "ResetMessage",
                popupRect,
                "Bạn có chắc chắn muốn xóa toàn bộ\ndữ liệu chơi không?\n\n<size=28><color=#7A4A2A>(Toàn bộ vàng và tiến trình màn chơi sẽ bị đặt lại)</color></size>",
                34f,
                UITheme.WoodDark
            );
            RectTransform mRect = msgTxt.rectTransform;
            mRect.anchorMin = mRect.anchorMax = new Vector2(0.5f, 0.5f);
            mRect.anchoredPosition = new Vector2(0f, 52f);
            mRect.sizeDelta = new Vector2(760f, 260f);
            msgTxt.lineSpacing = 6f;
        }

        StylePopupActionButton(popupRect.Find("YesButton"), new Vector2(-190f, -185f), "btn_coral_pill", "ĐỒNG Ý XÓA");
        StylePopupActionButton(popupRect.Find("NoButton"), new Vector2(190f, -185f), "btn_emerald_pill", "HỦY BỎ");
    }

    void StylePopupActionButton(Transform btnTr, Vector2 pos, string spriteName, string caption)
    {
        if (btnTr == null) return;
        RectTransform rect = btnTr as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(335f, 102f);
            rect.localScale = Vector3.one;
        }

        Image img = btnTr.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackRoundedSprite;
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            img.color = Color.white;
        }

        TextMeshProUGUI lbl = btnTr.GetComponentInChildren<TextMeshProUGUI>(true);
        if (lbl == null)
            lbl = UITheme.CreateText("Label", btnTr, caption, 30f, Color.white);
        else
        {
            UITheme.ApplyCleanFont(lbl);
            lbl.text = caption;
            lbl.fontSize = 30f;
            lbl.color = Color.white;
        }
        RectTransform lr = lbl.rectTransform;
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = new Vector2(12f, 8f);
        lr.offsetMax = new Vector2(-12f, -4f);
        UITheme.AddShadow(lbl.gameObject, new Color(0.10f, 0.04f, 0.02f, 0.78f), new Vector2(2f, -2f));
        UITheme.AddShadow(btnTr.gameObject, new Color(0.10f, 0.04f, 0.02f, 0.42f), new Vector2(0f, -7f));
        UITheme.AttachButtonJuice(btnTr.gameObject, 0.92f);
    }

    void CreateMenuToast()
    {
        if (mainCanvas.transform.Find("MenuToast") != null) return;

        Sprite headerSprite = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject toast = UITheme.CreateImageObject("MenuToast", mainCanvas.transform, headerSprite, Color.white, sliced: true, raycastTarget: false);
        RectTransform rect = toast.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(680f, 86f);

        menuToastGroup = toast.AddComponent<CanvasGroup>();
        menuToastGroup.alpha = 0f;
        menuToastGroup.blocksRaycasts = false;
        menuToastGroup.interactable = false;

        menuToastText = UITheme.CreateText("ToastText", toast.transform, "", 30f, UITheme.GoldSoft);
        UITheme.Stretch(menuToastText.rectTransform, 14f);
    }

    void ShowMenuToast(string msg)
    {
        if (menuToastGroup == null || menuToastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(MenuToastRoutine(msg));
    }

    IEnumerator MenuToastRoutine(string msg)
    {
        menuToastText.text = msg;
        menuToastGroup.transform.SetAsLastSibling();
        float elapsed = 0f;
        while (elapsed < 0.18f)
        {
            elapsed += Time.unscaledDeltaTime;
            menuToastGroup.alpha = Mathf.Clamp01(elapsed / 0.18f);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.5f);
        elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            menuToastGroup.alpha = 1f - Mathf.Clamp01(elapsed / 0.25f);
            yield return null;
        }
        menuToastGroup.alpha = 0f;
        toastRoutine = null;
    }

    IEnumerator PulsePlayButton(Transform target)
    {
        UIButtonJuice juice = target.GetComponent<UIButtonJuice>();
        while (target != null)
        {
            if (juice == null || !juice.IsPressed)
            {
                float factor = 1f + 0.028f * Mathf.Sin(Time.unscaledTime * 3.0f);
                target.localScale = Vector3.one * factor;
                if (juice != null) juice.UpdateRestScale(Vector3.one);
            }
            yield return null;
        }
    }

    public void ShowResetPopup()
    {
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        if (resetBackdrop != null)
        {
            resetBackdrop.transform.SetAsLastSibling();
            resetBackdrop.SetActive(true);
        }
        if (resetConfirmPopup != null)
        {
            resetConfirmPopup.transform.SetAsLastSibling();
            resetConfirmPopup.SetActive(true);
            StartCoroutine(PopupBounceRoutine(resetConfirmPopup.transform));
        }
    }

    public void CancelReset()
    {
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        if (resetConfirmPopup != null) resetConfirmPopup.SetActive(false);
        if (resetBackdrop != null) resetBackdrop.SetActive(false);
    }

    public void ConfirmResetData()
    {
        PlayerProfile.ResetAll(PlayerProfile.TotalGameLevels);

        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        Debug.Log("🗑 Đã xóa toàn bộ dữ liệu thành công!");

        if (resetConfirmPopup != null) resetConfirmPopup.SetActive(false);
        if (resetBackdrop != null) resetBackdrop.SetActive(false);

        RefreshPlayerInfo();
        ShowMenuToast("Đã đặt lại toàn bộ dữ liệu!");
    }

    IEnumerator PopupBounceRoutine(Transform target)
    {
        float duration = 0.22f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (target == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float mult = t < 0.72f
                ? Mathf.Lerp(0.80f, 1.06f, t / 0.72f)
                : Mathf.Lerp(1.06f, 1f, (t - 0.72f) / 0.28f);
            target.localScale = Vector3.one * mult;
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    public void PlayGame()
    {
        if (changingScene) return;
        Time.timeScale = 1f;
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.Save();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        ChangeScene("LevelSelection");
    }

    public void QuitGame()
    {
        Debug.Log("👋 Đã thoát game!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void ChangeScene(string sceneName)
    {
        changingScene = true;
        WordPronouncer.Stop();
        if (fadeGroup != null)
            StartCoroutine(FadeAndLoadScene(sceneName));
        else
            SceneManager.LoadScene(sceneName);
    }

    IEnumerator FadeAndLoadScene(string sceneName)
    {
        fadeGroup.transform.SetAsLastSibling();
        fadeGroup.blocksRaycasts = true;

        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Clamp01(elapsedTime / fadeDuration);
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }
}
