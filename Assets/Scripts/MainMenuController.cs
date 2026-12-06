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
    private TextMeshProUGUI footerWorldText;
    private TextMeshProUGUI playButtonLabel;
    private Image bgmToggleImg;
    private Image sfxToggleImg;
    private Image hapticToggleImg;
    private CanvasGroup menuToastGroup;
    private TextMeshProUGUI menuToastText;
    private Coroutine toastRoutine;
    private bool menuInitialized;
    private readonly List<RectTransform> logoTileRects = new List<RectTransform>();
    private readonly List<Vector2> logoTileBasePos = new List<Vector2>();
    private GameObject dailyGiftBadge;
    private GameObject dailyChallengeBadge;
    private GameObject wheelBadge;
    private GameObject questsBadge;
    private GameObject activeHubModal;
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
                cRect.anchoredPosition = new Vector2(48f, 0f);
                cRect.sizeDelta = new Vector2(58f, 58f);
                coinObj.GetComponent<Image>().preserveAspect = true;
                statsCoinIconRect = cRect;
            }

            statsText = UITheme.CreateText("StatsText", pill.transform, "", 28f, UITheme.GoldSoft);
            RectTransform tRect = statsText.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(coinSprite != null ? 88f : 18f, 6f);
            tRect.offsetMax = new Vector2(-18f, -6f);
            statsText.alignment = TextAlignmentOptions.MidlineLeft;
            UITheme.AddShadow(statsText.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));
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
    }

    void CreateFooterWorldPill(float bottomOffset)
    {
        if (mainCanvas.transform.Find("MenuFooterPill") != null) return;

        Sprite headerSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject footer = UITheme.CreateImageObject("MenuFooterPill", mainCanvas.transform, headerSp, new Color(1f, 1f, 1f, 0.92f), sliced: true, raycastTarget: false);
        RectTransform fRect = footer.GetComponent<RectTransform>();
        fRect.anchorMin = fRect.anchorMax = new Vector2(0.5f, 0f);
        fRect.pivot = new Vector2(0.5f, 0.5f);
        fRect.anchoredPosition = new Vector2(0f, 98f + bottomOffset);
        fRect.sizeDelta = new Vector2(660f, 64f);

        footerWorldText = UITheme.CreateText("FooterText", footer.transform, "", 25f, UITheme.GoldSoft);
        UITheme.Stretch(footerWorldText.rectTransform, 12f);
    }

    void RefreshPlayerInfo()
    {
        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 0);
        int coins = PlayerProfile.GetCoins();
        int stars = PlayerProfile.GetTotalStars(PlayerProfile.TotalGameLevels);
        int currentLevel = Mathf.Clamp(unlocked + 1, 1, PlayerProfile.TotalGameLevels);
        string rank = PlayerProfile.GetPlayerRankTitle();

        if (statsText != null)
            statsText.text = $"{coins} vàng  •  ★ {stars}";

        if (playButtonLabel != null)
            playButtonLabel.text = unlocked > 0 ? $"TIẾP TỤC (MÀN {currentLevel})" : "BẮT ĐẦU CHƠI";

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

        if (dailyGiftBadge != null) dailyGiftBadge.SetActive(PlayerProfile.CanClaimDailyLogin());
        if (wheelBadge != null) wheelBadge.SetActive(PlayerProfile.HasFreeSpinToday());
        if (dailyChallengeBadge != null) dailyChallengeBadge.SetActive(!PlayerProfile.IsDailyChallengeCompletedToday());
        if (questsBadge != null) questsBadge.SetActive((PlayerProfile.GetClaimableDailyQuestCount() + PlayerProfile.GetClaimableAchievementCount()) > 0);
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

        dailyGiftBadge = CreateHubButton(dock.transform, "BtnDailyGift", "btn_circle_gift", "Quà Ngày", -348f, OpenDailyLoginModal);
        wheelBadge = CreateHubButton(dock.transform, "BtnLuckyWheel", "btn_circle_wheel", "Vòng Quay", -174f, OpenLuckyWheelModal);
        dailyChallengeBadge = CreateHubButton(dock.transform, "BtnDailyChallenge", "btn_circle_daily", "Thử Thách", 0f, LaunchDailyChallenge);
        questsBadge = CreateHubButton(dock.transform, "BtnQuests", "btn_circle_quests", "Nhiệm Vụ", 174f, () => OpenQuestsAndAchievementsModal(true));
        CreateHubButton(dock.transform, "BtnVocabBook", "btn_circle_book", "Từ Vựng", 348f, OpenVocabModal);
    }

    GameObject CreateHubButton(Transform parent, string name, string spriteName, string caption, float posX, UnityEngine.Events.UnityAction onClick)
    {
        Sprite sp = UITheme.LoadProSprite(spriteName) ?? UITheme.FallbackCircleSprite;
        GameObject btnObj = UITheme.CreateImageObject(name, parent, sp, Color.white, sliced: false, raycastTarget: true);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(posX, 16f);
        rt.sizeDelta = new Vector2(98f, 98f);
        btnObj.GetComponent<Image>().preserveAspect = true;
        UITheme.AddShadow(btnObj, new Color(0.08f, 0.04f, 0.02f, 0.45f), new Vector2(0f, -6f));

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnObj.GetComponent<Image>();
        btn.onClick.AddListener(onClick);
        UITheme.AttachButtonJuice(btnObj, 0.90f);

        Sprite pillSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject pill = UITheme.CreateImageObject("LabelPill", btnObj.transform, pillSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform pr = pill.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
        pr.pivot = new Vector2(0.5f, 1f);
        pr.anchoredPosition = new Vector2(0f, -6f);
        pr.sizeDelta = new Vector2(142f, 34f);

        TextMeshProUGUI lbl = UITheme.CreateText("Caption", pill.transform, caption, 20f, Color.white);
        lbl.textWrappingMode = TextWrappingModes.NoWrap;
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
            Destroy(activeHubModal);
            activeHubModal = null;
        }
    }

    Transform CreateHubModalShell(string title, float cardHeight, out GameObject cardOut)
    {
        CloseActiveHubModal();
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        activeHubModal = UITheme.CreateImageObject("HubModalOverlay", mainCanvas.transform, null, UITheme.BackdropDim, sliced: false, raycastTarget: true);
        UITheme.Stretch(activeHubModal.GetComponent<RectTransform>());
        Button dimBtn = activeHubModal.AddComponent<Button>();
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
                RefreshPlayerInfo();
                ShowMenuToast($"Nhận quà điểm danh +{gold} vàng!");
                CloseActiveHubModal();
            }
        });
        UITheme.AttachButtonJuice(claimObj, 0.93f);
        TextMeshProUGUI cTxt = UITheme.CreateText("ClaimTxt", claimObj.transform, canClaim ? $"NHẬN +{PlayerProfile.DailyLoginRewards[currentDay]} VÀNG" : "HÔM NAY ĐÃ NHẬN", 32f, canClaim ? UITheme.WoodDark : Color.white);
        UITheme.Stretch(cTxt.rectTransform, 6f);
    }

    void LaunchDailyChallenge()
    {
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        int dailyIdx = PlayerProfile.GetDailyChallengeLevelIndex(PlayerProfile.TotalGameLevels);
        PlayerPrefs.SetInt("SelectedLevel", dailyIdx);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 1);
        PlayerPrefs.Save();

        if (fadeGroup != null)
            StartCoroutine(FadeAndLoadScene("Gameplay"));
        else
            SceneManager.LoadScene("Gameplay");
    }

    RectTransform CreateModalScrollArea(Transform card, float topY, float bottomY, out GameObject contentObj)
    {
        GameObject srObj = new GameObject("ModalScroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
        srObj.transform.SetParent(card, false);
        RectTransform srRect = srObj.GetComponent<RectTransform>();
        srRect.anchorMin = new Vector2(0f, 0f);
        srRect.anchorMax = new Vector2(1f, 1f);
        srRect.offsetMin = new Vector2(44f, bottomY);
        srRect.offsetMax = new Vector2(-44f, -topY);

        ScrollRect sr = srObj.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.viewport = srRect;
        sr.movementType = ScrollRect.MovementType.Elastic;

        contentObj = new GameObject("Content", typeof(RectTransform));
        contentObj.transform.SetParent(srObj.transform, false);
        RectTransform cRect = contentObj.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0f, 1f);
        cRect.anchorMax = new Vector2(1f, 1f);
        cRect.pivot = new Vector2(0.5f, 1f);
        cRect.anchoredPosition = Vector2.zero;
        sr.content = cRect;
        return cRect;
    }

    void OpenVocabModal()
    {
        GameObject card;
        CreateHubModalShell("SỔ TAY TỪ VỰNG", 1040f, out card);
        var entries = PlayerProfile.GetLearnedVocab();

        TextMeshProUGUI sub = UITheme.CreateText("VocabSub", card.transform, $"Đã ghi nhớ: {entries.Count} từ vựng", 27f, UITheme.TextMuted);
        RectTransform sRect = sub.rectTransform;
        sRect.anchorMin = sRect.anchorMax = new Vector2(0.5f, 1f);
        sRect.anchoredPosition = new Vector2(0f, -88f);
        sRect.sizeDelta = new Vector2(760f, 44f);

        GameObject content;
        RectTransform cRect = CreateModalScrollArea(card.transform, 130f, 148f, out content);

        if (entries.Count == 0)
        {
            cRect.sizeDelta = new Vector2(0f, 240f);
            TextMeshProUGUI empty = UITheme.CreateText("EmptyVocab", content.transform, "Sổ tay chưa có từ nào.\nHãy hoàn thành màn chơi đầu tiên để lưu từ mới kèm nghĩa tiếng Việt!", 30f, UITheme.WoodDark, FontStyles.Normal);
            UITheme.Stretch(empty.rectTransform, 24f);
            return;
        }

        const float rowH = 82f;
        const float gap = 12f;
        cRect.sizeDelta = new Vector2(0f, entries.Count * (rowH + gap) + 12f);
        for (int i = 0; i < entries.Count; i++)
        {
            GameObject row = UITheme.CreateImageObject($"VocabRow_{i}", content.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.85f), sliced: true, raycastTarget: false);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0f, 1f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.pivot = new Vector2(0.5f, 1f);
            rr.anchoredPosition = new Vector2(0f, -i * (rowH + gap));
            rr.sizeDelta = new Vector2(0f, rowH);

            TextMeshProUGUI wordTxt = UITheme.CreateText("Word", row.transform, entries[i].word, 28f, UITheme.WoodDark);
            wordTxt.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform wr = wordTxt.rectTransform;
            wr.anchorMin = new Vector2(0f, 0f);
            wr.anchorMax = new Vector2(0.38f, 1f);
            wr.offsetMin = new Vector2(24f, 4f);
            wr.offsetMax = new Vector2(-8f, -4f);

            TextMeshProUGUI meanTxt = UITheme.CreateText("Meaning", row.transform, entries[i].meaning, 25f, UITheme.TextMuted, FontStyles.Normal);
            meanTxt.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform mr = meanTxt.rectTransform;
            mr.anchorMin = new Vector2(0.38f, 0f);
            mr.anchorMax = new Vector2(1f, 1f);
            mr.offsetMin = new Vector2(8f, 4f);
            mr.offsetMax = new Vector2(-24f, -4f);
        }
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
        string spinLbl = free ? "QUAY MIỄN PHÍ (1/1)" : (adLeft > 0 ? $"XEM QC QUAY THÊM ({adLeft}/2)" : "HẾT LƯỢT HÔM NAY");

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
                PlayerProfile.ConsumeFreeSpin();
                StartCoroutine(SpinWheelRoutine(wr, spinBtn, sTxt, prizeDesc));
            }
            else if (PlayerProfile.RemainingAdSpinsToday() > 0)
            {
                AdRewardService.ShowRewardedAd(this, "lucky_wheel", () =>
                {
                    PlayerProfile.ConsumeAdSpin();
                    StartCoroutine(SpinWheelRoutine(wr, spinBtn, sTxt, prizeDesc));
                });
            }
        });
        UITheme.AttachButtonJuice(spinObj, 0.93f);
    }

    IEnumerator SpinWheelRoutine(RectTransform wheelRt, Button spinBtn, TextMeshProUGUI spinTxt, TextMeshProUGUI prizeDesc)
    {
        isSpinningWheel = true;
        if (spinBtn != null) spinBtn.interactable = false;
        if (spinTxt != null) spinTxt.text = "ĐANG QUAY...";

        int targetIdx = Random.Range(0, PlayerProfile.WheelRewards.Length);
        float startZ = wheelRt != null ? wheelRt.localEulerAngles.z : 0f;
        float targetAngle = 360f * 5f + targetIdx * 45f + 22.5f;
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

        int gold = PlayerProfile.WheelRewards[targetIdx];
        PlayerProfile.AddCoins(gold);
        if (SoundManager.instance != null) SoundManager.instance.PlayWin();
        if (wheelRt != null) GameVFX.SpawnCoinBurst(this, wheelRt.position, statsCoinIconRect, 8);
        RefreshPlayerInfo();
        if (prizeDesc != null) prizeDesc.text = $"<color=#C67C00>CHÚC MỪNG! BẠN TRÚNG +{gold} VÀNG!</color>";
        ShowMenuToast($"Vòng quay may mắn: +{gold} vàng!");

        int adLeft = PlayerProfile.RemainingAdSpinsToday();
        if (spinBtn != null) spinBtn.interactable = adLeft > 0;
        if (spinTxt != null) spinTxt.text = adLeft > 0 ? $"XEM QC QUAY THÊM ({adLeft}/2)" : "HẾT LƯỢT HÔM NAY";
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
        cRect.sizeDelta = new Vector2(0f, count * (rowH + gap) + 12f);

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
            RectTransform tr = tTxt.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.50f);
            tr.anchorMax = new Vector2(0.68f, 0.94f);
            tr.offsetMin = new Vector2(22f, 0f);
            tr.offsetMax = new Vector2(-8f, 0f);

            TextMeshProUGUI dTxt = UITheme.CreateText("Desc", row.transform, desc, 22f, UITheme.TextMuted, FontStyles.Normal);
            dTxt.alignment = TextAlignmentOptions.MidlineLeft;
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
        if (Input.GetKeyDown(KeyCode.Escape))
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

        // Hàng 3 nút tròn điều khiển Nhạc nền / Âm thanh / Rung phản hồi
        bgmToggleImg = CreateSettingCircleToggle(card.transform, "SettingBGM", new Vector2(-240f, 355f), "Nhạc nền", ToggleMenuBGM);
        sfxToggleImg = CreateSettingCircleToggle(card.transform, "SettingSFX", new Vector2(0f, 355f), "Âm thanh", ToggleMenuSFX);
        hapticToggleImg = CreateSettingCircleToggle(card.transform, "SettingHaptic", new Vector2(240f, 355f), "Rung", ToggleMenuHaptics);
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
        CreateSettingPillRow(card.transform, "RowRate", "ĐÁNH GIÁ 5 SAO TRÊN CH PLAY", "btn_gold_ribbon", new Vector2(0f, -80f), () =>
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayButton();
            Application.OpenURL("market://details?id=" + Application.identifier);
        }, darkText: true);
        CreateSettingPillRow(card.transform, "RowPrivacy", "CHÍNH SÁCH QUYỀN RIÊNG TƯ", "btn_emerald_pill", new Vector2(0f, -180f), OpenPrivacyPolicyModal);
        CreateSettingPillRow(card.transform, "RowReset", "ĐẶT LẠI TOÀN BỘ DỮ LIỆU", "btn_coral_pill", new Vector2(0f, -280f), () =>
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

        GameObject bg = UITheme.CreateImageObject("Background", sliderObj.transform, UITheme.FallbackRoundedSprite, new Color(0.24f, 0.16f, 0.10f, 0.28f), true, false);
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

    Image CreateSettingCircleToggle(Transform parent, string name, Vector2 pos, string caption, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = UITheme.CreateImageObject(name, parent, UITheme.FallbackCircleSprite, Color.white, sliced: false, raycastTarget: true);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(126f, 126f);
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

    void OpenCoinShopModal()
    {
        GameObject card;
        CreateHubModalShell("CỬA HÀNG & GIAO DIỆN", 1080f, out card);

        int coins = PlayerProfile.GetCoins();
        int remainingAds = AdRewardService.RemainingDailyAds();
        TextMeshProUGUI info = UITheme.CreateText("ShopInfo", card.transform,
            $"Số dư: <b><color=#C67C00>{coins} vàng</color></b>   •   Quảng cáo còn: {remainingAds}/{AdRewardService.MaxDailyAds}",
            27f, UITheme.WoodDark);
        RectTransform ir = info.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f);
        ir.anchoredPosition = new Vector2(0f, -92f);
        ir.sizeDelta = new Vector2(820f, 48f);

        bool canAd = AdRewardService.CanWatchRewardedAd();
        CreateSettingPillRow(card.transform, "ShopAdBtn", canAd ? "XEM QUẢNG CÁO (+50 VÀNG)" : "HẾT LƯỢT QUẢNG CÁO HÔM NAY", canAd ? "btn_gold_ribbon" : "panel_glass_header", new Vector2(0f, 344f), () =>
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
                OpenCoinShopModal();
            });
        }, darkText: canAd);

        TextMeshProUGUI sec = UITheme.CreateText("ThemeSec", card.transform, "GIAO DIỆN BẢNG CHỮ", 28f, UITheme.WoodDark);
        RectTransform sr = sec.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 1f);
        sr.anchoredPosition = new Vector2(0f, -262f);
        sr.sizeDelta = new Vector2(800f, 46f);

        int equipped = PlayerProfile.GetEquippedTheme();
        for (int t = 0; t < PlayerProfile.Themes.Length; t++)
        {
            var th = PlayerProfile.Themes[t];
            bool unlocked = PlayerProfile.IsThemeUnlocked(t);
            bool isEquipped = (t == equipped);
            float yPos = 158f - t * 124f;

            GameObject row = UITheme.CreateImageObject($"ThemeRow_{t}", card.transform, UITheme.FallbackRoundedSprite, new Color(0.92f, 0.87f, 0.77f, 0.90f), true, false);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
            rr.anchoredPosition = new Vector2(0f, yPos);
            rr.sizeDelta = new Vector2(790f, 108f);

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
                        OpenCoinShopModal();
                    }
                    else if (PlayerProfile.PurchaseTheme(themeIdx))
                    {
                        if (SoundManager.instance != null) SoundManager.instance.PlayWin();
                        RefreshPlayerInfo();
                        ShowMenuToast($"Đã mua và trang bị {th.name}!");
                        OpenCoinShopModal();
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
            "• Bạn có thể xóa sạch toàn bộ dữ liệu bất kỳ lúc nào tại <b>Cài Đặt → Đặt Lại Toàn Bộ Dữ Liệu</b>.",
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
        PlayerPrefs.DeleteKey("Coins");
        PlayerPrefs.DeleteKey("UnlockedLevel");
        PlayerPrefs.DeleteKey("SelectedLevel");
        PlayerPrefs.Save();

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
        Time.timeScale = 1f;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        if (fadeGroup != null)
            StartCoroutine(FadeAndLoadScene("LevelSelection"));
        else
            SceneManager.LoadScene("LevelSelection");
    }

    public void QuitGame()
    {
        Debug.Log("👋 Đã thoát game!");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator FadeAndLoadScene(string sceneName)
    {
        fadeGroup.transform.SetAsLastSibling();
        fadeGroup.blocksRaycasts = true;

        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeGroup.alpha = Mathf.Clamp01(elapsedTime / fadeDuration);
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }
}
