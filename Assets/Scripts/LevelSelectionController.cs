using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LevelSelectionController : MonoBehaviour
{
    public Button[] levelButtons;

    [Header("Auto Scroll Settings")]
    public ScrollRect mapScrollRect;
    public RectTransform contentPanel;
    public TextAsset levelDatabaseFile;

    private const int LevelsPerChapter = 10;
    private const int TotalChapters = 8;
    private const int DefaultTotalLevels = LevelsPerChapter * TotalChapters; // 80 màn
    private const float MapWidth = 1080f;
    private const float ChapterHeight = 2050f;
    private const float BottomMapPadding = 220f;
    private const float TopMapPadding = 320f;
    private const float MapHeight = BottomMapPadding + ChapterHeight * TotalChapters + TopMapPadding;

    struct ChapterInfo
    {
        public string tabName;
        public string chapterTitle;
        public string bgSprite;
        public string decoSprite;
        public string tabSprite;
        public Color accentColor;
        public Color trailDotColor;
        public bool lightTextOnTab;
    }

    static readonly ChapterInfo[] Chapters =
    {
        new ChapterInfo
        {
            tabName = "ĐÔNG\n1-10",
            chapterTitle = "MÙA ĐÔNG  •  LÀNG TUYẾT",
            bgSprite = "bg_world_1_snow",
            decoSprite = "deco_biome_0",
            tabSprite = "btn_sky_pill",
            accentColor = new Color(0.45f, 0.85f, 1f, 1f),
            trailDotColor = new Color(0.78f, 0.94f, 1f, 0.72f),
            lightTextOnTab = true
        },
        new ChapterInfo
        {
            tabName = "SA MẠC\n11-20",
            chapterTitle = "MÙA HÈ  •  SA MẠC NẮNG",
            bgSprite = "bg_world_2_desert",
            decoSprite = "deco_biome_1",
            tabSprite = "btn_gold_ribbon",
            accentColor = new Color(1f, 0.80f, 0.28f, 1f),
            trailDotColor = new Color(1f, 0.88f, 0.56f, 0.72f),
            lightTextOnTab = false
        },
        new ChapterInfo
        {
            tabName = "RỪNG\n21-30",
            chapterTitle = "MÙA XUÂN  •  RỪNG NGÀN NĂM",
            bgSprite = "bg_world_3_forest",
            decoSprite = "deco_biome_2",
            tabSprite = "btn_emerald_pill",
            accentColor = new Color(0.32f, 0.90f, 0.56f, 1f),
            trailDotColor = new Color(0.68f, 0.98f, 0.74f, 0.72f),
            lightTextOnTab = true
        },
        new ChapterInfo
        {
            tabName = "NÚI LỬA\n31-40",
            chapterTitle = "MÙA THU ĐÊM  •  ĐỈNH NÚI LỬA",
            bgSprite = "bg_world_4_volcano",
            decoSprite = "deco_biome_3",
            tabSprite = "btn_coral_pill",
            accentColor = new Color(1f, 0.54f, 0.42f, 1f),
            trailDotColor = new Color(1f, 0.72f, 0.54f, 0.72f),
            lightTextOnTab = true
        },
        new ChapterInfo
        {
            tabName = "BIỂN\n41-50",
            chapterTitle = "ĐẠI DƯƠNG  •  RẠN SAN HÔ NGỌC",
            bgSprite = "bg_world_5_ocean",
            decoSprite = "deco_biome_4",
            tabSprite = "btn_sky_pill",
            accentColor = new Color(0.38f, 0.92f, 0.96f, 1f),
            trailDotColor = new Color(0.66f, 0.96f, 1f, 0.72f),
            lightTextOnTab = true
        },
        new ChapterInfo
        {
            tabName = "VŨ TRỤ\n51-60",
            chapterTitle = "VŨ TRỤ  •  ĐÀI THIÊN VĂN",
            bgSprite = "bg_world_6_cosmos",
            decoSprite = "deco_biome_5",
            tabSprite = "btn_gold_ribbon",
            accentColor = new Color(0.84f, 0.68f, 1f, 1f),
            trailDotColor = new Color(0.86f, 0.76f, 1f, 0.72f),
            lightTextOnTab = false
        },
        new ChapterInfo
        {
            tabName = "ANH ĐÀO\n61-70",
            chapterTitle = "MÙA HOA  •  ĐỒI ANH ĐÀO",
            bgSprite = "bg_world_7_sakura",
            decoSprite = "deco_biome_6",
            tabSprite = "btn_coral_pill",
            accentColor = new Color(1f, 0.78f, 0.88f, 1f),
            trailDotColor = new Color(1f, 0.86f, 0.92f, 0.78f),
            lightTextOnTab = true
        },
        new ChapterInfo
        {
            tabName = "MÂY TRỜI\n71-80",
            chapterTitle = "THÁNH ĐỊA  •  THÀNH PHỐ MÂY",
            bgSprite = "bg_world_8_sky",
            decoSprite = "deco_biome_7",
            tabSprite = "btn_sky_pill",
            accentColor = new Color(1f, 0.92f, 0.62f, 1f),
            trailDotColor = new Color(1f, 0.96f, 0.80f, 0.78f),
            lightTextOnTab = true
        }
    };

    private Canvas mainCanvas;
    private AmbientEffectUI ambientEffect;
    private Coroutine pulseRoutine;
    private Coroutine chestPulseRoutine;
    private Coroutine scrollAnimRoutine;
    private Coroutine toastRoutine;
    private ScrollRect tabScrollRect;
    private readonly List<Image> chapterTabImages = new List<Image>();
    private readonly List<RectTransform> chapterTabRects = new List<RectTransform>();
    private readonly List<LevelData> loadedLevels = new List<LevelData>();
    private int activeChapterTab = -1;
    private int currentUnlockedLevel;
    private bool changingScene;

    private TextMeshProUGUI headerStatsText;
    private TextMeshProUGUI chestBadgeText;
    private Transform chestButtonTransform;
    private CanvasGroup mapToastGroup;
    private TextMeshProUGUI mapToastText;

    void Start()
    {
        Time.timeScale = 1f;
        if (SoundManager.instance != null) SoundManager.instance.PlayBgmTrack(SoundManager.BgmTrack.Menu);
        mainCanvas = UITheme.FindRootCanvas(this);
        if (mainCanvas != null) UITheme.NormalizeCanvasScaler(mainCanvas);

        LoadLevelsMetadata();
        NormalizeMapContent();
        BuildChapterBackgrounds();
        BuildAdditionalLevels();
        ArrangeLevelsOnTrail();
        BuildTrailDotsLayer();
        BuildChapterLandmarks();
        PolishScrollView();

        currentUnlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 0);
        int targetIndex = Mathf.Clamp(currentUnlockedLevel, 0, Mathf.Max(0, levelButtons.Length - 1));

        CreateChapterGateways(currentUnlockedLevel);

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null) continue;
            bool isUnlocked = i <= currentUnlockedLevel;
            levelButtons[i].interactable = isUnlocked;
            ApplyLevelNodeStyle(levelButtons[i], i, currentUnlockedLevel);
            levelButtons[i].transform.SetAsLastSibling();
        }

        BuildChapterBossChests();

        ambientEffect = AmbientEffectUI.Attach(mainCanvas != null ? mainCanvas.transform : null, AmbientEffectUI.Theme.WinterSnow);
        if (ambientEffect != null && mapScrollRect != null)
            ambientEffect.transform.SetSiblingIndex(mapScrollRect.transform.GetSiblingIndex() + 1);

        CreateMapChrome(currentUnlockedLevel, targetIndex);
        int startChapter = Mathf.Clamp(targetIndex / LevelsPerChapter, 0, TotalChapters - 1);
        HighlightChapterTab(startChapter);
        if (ambientEffect != null) ambientEffect.SetTheme((AmbientEffectUI.Theme)startChapter);

        if (targetIndex >= 0 && targetIndex < levelButtons.Length && levelButtons[targetIndex] != null)
        {
            pulseRoutine = StartCoroutine(PulseCurrentLevelButton(levelButtons[targetIndex].transform));
            if (mapScrollRect != null && contentPanel != null)
                StartCoroutine(SnapToLevelCoroutine(targetIndex));
        }
    }

    void LoadLevelsMetadata()
    {
        loadedLevels.Clear();
        if (levelDatabaseFile == null)
            levelDatabaseFile = Resources.Load<TextAsset>("Levels");
        if (levelDatabaseFile != null)
        {
            LevelCollection collection = JsonUtility.FromJson<LevelCollection>(levelDatabaseFile.text);
            if (collection?.levels != null)
                loadedLevels.AddRange(collection.levels);
        }
    }

    void Update()
    {
        if (GameInput.IsBackPressedThisFrame())
        {
            BackToMenu();
            return;
        }

        if (mapScrollRect == null || chapterTabImages.Count == 0) return;

        float viewportH = mapScrollRect.viewport != null ? mapScrollRect.viewport.rect.height : 1920f;
        float scrollable = Mathf.Max(1f, MapHeight - viewportH);
        float centerY = Mathf.Clamp01(mapScrollRect.verticalNormalizedPosition) * scrollable + viewportH * 0.5f;
        int visibleChapter = Mathf.Clamp((int)((centerY - BottomMapPadding) / ChapterHeight), 0, TotalChapters - 1);

        if (visibleChapter != activeChapterTab)
        {
            HighlightChapterTab(visibleChapter);
            if (ambientEffect != null)
                ambientEffect.SetTheme((AmbientEffectUI.Theme)visibleChapter);
        }
    }

    void NormalizeMapContent()
    {
        if (contentPanel == null) return;
        contentPanel.localScale = Vector3.one;
        contentPanel.anchorMin = new Vector2(0f, 0f);
        contentPanel.anchorMax = new Vector2(1f, 0f);
        contentPanel.pivot = new Vector2(0.5f, 0f);
        contentPanel.offsetMin = Vector2.zero;
        contentPanel.offsetMax = Vector2.zero;
        contentPanel.sizeDelta = new Vector2(0f, MapHeight);
        contentPanel.anchoredPosition = Vector2.zero;

        Image mapImg = contentPanel.GetComponent<Image>();
        if (mapImg != null)
        {
            mapImg.sprite = null;
            mapImg.color = Color.clear;
            mapImg.raycastTarget = false;
        }
    }

    void BuildChapterBackgrounds()
    {
        if (contentPanel == null) return;

        for (int c = 0; c < TotalChapters; c++)
        {
            string name = $"ChapterBg_{c}";
            if (contentPanel.Find(name) != null) continue;

            Sprite bgSp = UITheme.LoadProSprite(Chapters[c].bgSprite);
            GameObject bgObj = UITheme.CreateImageObject(name, contentPanel, bgSp, Color.white, sliced: false, raycastTarget: false);
            RectTransform rt = bgObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            float bgY = c == 0 ? 0f : BottomMapPadding + c * ChapterHeight;
            float bgH = ChapterHeight + (c == 0 ? BottomMapPadding : 0f) + (c == TotalChapters - 1 ? TopMapPadding : 0f);
            rt.anchoredPosition = new Vector2(0f, bgY);
            rt.sizeDelta = new Vector2(0f, bgH);
            bgObj.GetComponent<Image>().preserveAspect = false;
            bgObj.transform.SetSiblingIndex(c);
        }

        Sprite seamSp = UITheme.LoadProSprite("chapter_seam");
        for (int c = 1; c < TotalChapters; c++)
        {
            string seamName = $"ChapterSeam_{c}";
            if (contentPanel.Find(seamName) != null) continue;

            GameObject seamObj = UITheme.CreateImageObject(seamName, contentPanel, seamSp, Color.white, sliced: false, raycastTarget: false);
            RectTransform rt = seamObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, BottomMapPadding + c * ChapterHeight);
            rt.sizeDelta = new Vector2(0f, 240f);
            seamObj.transform.SetSiblingIndex(TotalChapters + c - 1);
        }
    }

    void BuildAdditionalLevels()
    {
        if (contentPanel == null || levelButtons == null || levelButtons.Length == 0) return;

        int targetCount = loadedLevels.Count > 0 ? loadedLevels.Count : DefaultTotalLevels;
        if (targetCount <= levelButtons.Length) return;

        int oldCount = levelButtons.Length;
        Button templateBtn = levelButtons[oldCount - 1];
        System.Array.Resize(ref levelButtons, targetCount);

        for (int i = oldCount; i < targetCount; i++)
        {
            Button button = Instantiate(templateBtn, contentPanel);
            button.name = "Btn_Level_" + (i + 1);
            button.onClick.RemoveAllListeners();
            int index = i;
            button.onClick.AddListener(() => SelectLevel(index));
            levelButtons[i] = button;
        }
    }

    static Vector2 GetNodePosition(int index)
    {
        int chapter = index / LevelsPerChapter;
        int localIdx = index % LevelsPerChapter;
        float x = Mathf.Sin(index * 0.72f) * 275f;
        float y = BottomMapPadding + chapter * ChapterHeight + 310f + localIdx * 172f;
        return new Vector2(x, y);
    }

    void ArrangeLevelsOnTrail()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null) continue;

            RectTransform rect = levelButtons[i].GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = GetNodePosition(i);
            levelButtons[i].name = "Btn_Level_" + (i + 1);

            levelButtons[i].onClick.RemoveAllListeners();
            int levelIndex = i;
            levelButtons[i].onClick.AddListener(() => SelectLevel(levelIndex));
        }
    }

    void BuildTrailDotsLayer()
    {
        if (contentPanel == null || levelButtons.Length < 2) return;
        if (contentPanel.Find("TrailDotsLayer") != null) return;

        GameObject layer = new GameObject("TrailDotsLayer", typeof(RectTransform));
        layer.transform.SetParent(contentPanel, false);
        RectTransform lRect = layer.GetComponent<RectTransform>();
        lRect.anchorMin = lRect.anchorMax = new Vector2(0.5f, 0f);
        lRect.pivot = new Vector2(0.5f, 0f);
        lRect.sizeDelta = new Vector2(MapWidth, MapHeight);
        lRect.anchoredPosition = Vector2.zero;
        layer.transform.SetSiblingIndex(TotalChapters * 2 - 1);

        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 0);
        Sprite dotSp = UITheme.FallbackCircleSprite;
        Color clearedDotCol = new Color(0.32f, 0.92f, 0.60f, 0.90f);

        for (int i = 0; i < levelButtons.Length - 1; i++)
        {
            Vector2 p0 = GetNodePosition(i);
            Vector2 p1 = GetNodePosition(i + 1);
            Vector2 mid = (p0 + p1) * 0.5f + new Vector2((i % 2 == 0 ? 45f : -45f), 0f);
            bool clearedSeg = i < unlocked;
            int chapter = Mathf.Clamp(i / LevelsPerChapter, 0, Chapters.Length - 1);
            Color dotCol = clearedSeg ? clearedDotCol : Chapters[chapter].trailDotColor;

            const int dotsPerSegment = 6;
            for (int d = 1; d < dotsPerSegment; d++)
            {
                float t = d / (float)dotsPerSegment;
                float omt = 1f - t;
                Vector2 pos = (omt * omt) * p0 + (2f * omt * t) * mid + (t * t) * p1;

                GameObject dot = UITheme.CreateImageObject($"Dot_{i}_{d}", layer.transform, dotSp, dotCol, sliced: false, raycastTarget: false);
                RectTransform dr = dot.GetComponent<RectTransform>();
                dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0f);
                dr.pivot = new Vector2(0.5f, 0.5f);
                dr.anchoredPosition = pos;
                dr.sizeDelta = new Vector2(18f, 18f);
            }
        }
    }

    void BuildChapterLandmarks()
    {
        if (contentPanel == null) return;
        for (int c = 0; c < TotalChapters; c++)
        {
            string name = $"BiomeLandmark_{c}";
            if (contentPanel.Find(name) != null) continue;

            Sprite decoSp = UITheme.LoadProSprite(Chapters[c].decoSprite);
            if (decoSp == null) continue;

            GameObject deco = UITheme.CreateImageObject(name, contentPanel, decoSp, new Color(1f, 1f, 1f, 0.92f), sliced: false, raycastTarget: false);
            RectTransform rt = deco.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float sideX = (c % 2 == 0) ? 360f : -360f;
            rt.anchoredPosition = new Vector2(sideX, BottomMapPadding + c * ChapterHeight + 920f);
            rt.sizeDelta = new Vector2(142f, 142f);
            deco.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(deco, new Color(0f, 0f, 0f, 0.34f), new Vector2(0f, -8f));
        }
    }

    void BuildChapterBossChests()
    {
        if (contentPanel == null) return;
        Sprite chestSp = UITheme.LoadProSprite("icon_chest");
        if (chestSp == null) return;

        for (int c = 0; c < TotalChapters; c++)
        {
            string objName = $"ChapterBossChest_{c}";
            if (contentPanel.Find(objName) != null) continue;

            int bossIndex = c * LevelsPerChapter + (LevelsPerChapter - 1);
            if (bossIndex >= levelButtons.Length) continue;

            Vector2 bossPos = GetNodePosition(bossIndex);
            float sideX = bossPos.x > 0f ? -182f : 182f;
            bool unlocked = PlayerProfile.IsChapterChestUnlocked(c);
            bool claimed = PlayerProfile.IsChapterChestClaimed(c);

            GameObject chestObj = UITheme.CreateImageObject(objName, contentPanel, chestSp, claimed ? new Color(1f, 1f, 1f, 0.50f) : (unlocked ? Color.white : new Color(0.65f, 0.70f, 0.78f, 0.78f)), sliced: false, raycastTarget: true);
            RectTransform cr = chestObj.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = bossPos + new Vector2(sideX, 0f);
            cr.sizeDelta = new Vector2(96f, 96f);
            chestObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(chestObj, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -6f));

            string badgeText = claimed ? "ĐÃ MỞ" : (unlocked ? "NHẬN +60" : $"CHƯƠNG {c + 1}");
            Sprite pillSp = UITheme.LoadProSprite(unlocked && !claimed ? "btn_gold_ribbon" : "panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject badge = UITheme.CreateImageObject("Badge", chestObj.transform, pillSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform br = badge.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0f, -14f);
            br.sizeDelta = new Vector2(126f, 34f);

            TextMeshProUGUI lbl = UITheme.CreateText("Txt", badge.transform, badgeText, 18f, unlocked && !claimed ? UITheme.WoodDark : Color.white);
            UITheme.Stretch(lbl.rectTransform, 4f);

            Button btn = chestObj.AddComponent<Button>();
            btn.targetGraphic = chestObj.GetComponent<Image>();
            int chapterIdx = c;
            btn.onClick.AddListener(() => OnChapterBossChestClicked(chapterIdx, chestObj));
            UITheme.AttachButtonJuice(chestObj, 0.90f);
        }
    }

    void OnChapterBossChestClicked(int chapterIdx, GameObject chestObj)
    {
        if (PlayerProfile.IsChapterChestClaimed(chapterIdx))
        {
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            ShowMapToast($"Bạn đã nhận Rương Trùm Chương {chapterIdx + 1} rồi!", Color.white);
            return;
        }

        if (!PlayerProfile.IsChapterChestUnlocked(chapterIdx))
        {
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            ShowMapToast($"Vượt hết Màn {(chapterIdx + 1) * 10} để mở Rương Chương (+60 vàng)!", UITheme.GoldSoft);
            return;
        }

        int reward = PlayerProfile.ClaimChapterChest(chapterIdx);
        if (reward > 0)
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayChestOpen();
            GameVFX.SpawnCoinBurst(this, chestObj.transform.position, chestButtonTransform as RectTransform, 8);
            RefreshMapHeaderAndChest();
            ShowMapToast($"Rương Trùm Chương {chapterIdx + 1}! +{reward} vàng!", UITheme.GoldSoft);

            chestObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.50f);
            TextMeshProUGUI lbl = chestObj.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.text = "ĐÃ MỞ";
                lbl.color = Color.white;
            }
        }
    }

    void PolishScrollView()
    {
        if (mapScrollRect == null) return;

        mapScrollRect.horizontal = false;
        mapScrollRect.vertical = true;
        mapScrollRect.inertia = true;
        mapScrollRect.decelerationRate = 0.12f;
        mapScrollRect.scrollSensitivity = 42f;
        mapScrollRect.movementType = ScrollRect.MovementType.Elastic;
        mapScrollRect.elasticity = 0.1f;

        Image scrollBg = mapScrollRect.GetComponent<Image>();
        if (scrollBg != null)
        {
            scrollBg.sprite = null;
            scrollBg.color = new Color(0.06f, 0.10f, 0.16f, 1f);
        }

        if (mapScrollRect.verticalScrollbar != null)
        {
            GameObject vBar = mapScrollRect.verticalScrollbar.gameObject;
            mapScrollRect.verticalScrollbar = null;
            vBar.SetActive(false);
        }
        if (mapScrollRect.horizontalScrollbar != null)
        {
            GameObject hBar = mapScrollRect.horizontalScrollbar.gameObject;
            mapScrollRect.horizontalScrollbar = null;
            hBar.SetActive(false);
        }
        foreach (Scrollbar sb in mapScrollRect.GetComponentsInChildren<Scrollbar>(true))
            sb.gameObject.SetActive(false);

        RectTransform svRect = mapScrollRect.GetComponent<RectTransform>();
        if (svRect != null) UITheme.Stretch(svRect);
        if (mapScrollRect.viewport != null) UITheme.Stretch(mapScrollRect.viewport);
    }

    void CreateChapterGateways(int unlockedLevel)
    {
        if (contentPanel == null) return;

        Sprite bannerSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        Sprite starSp = UITheme.LoadProSprite("icon_star");

        for (int c = 0; c < TotalChapters; c++)
        {
            string objName = $"ChapterGateway_{c}";
            if (contentPanel.Find(objName) != null) continue;

            ChapterInfo info = Chapters[c];
            int chapterStart = c * LevelsPerChapter;
            int doneInChapter = PlayerProfile.GetChapterCompletedCount(c);
            int starsInChapter = PlayerProfile.GetChapterStars(c);
            bool chapterUnlocked = unlockedLevel >= chapterStart;

            GameObject gate = UITheme.CreateImageObject(objName, contentPanel, bannerSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform gRect = gate.GetComponent<RectTransform>();
            gRect.anchorMin = gRect.anchorMax = new Vector2(0.5f, 0f);
            gRect.pivot = new Vector2(0.5f, 0.5f);
            gRect.anchoredPosition = new Vector2(0f, BottomMapPadding + c * ChapterHeight + 135f);
            gRect.sizeDelta = new Vector2(930f, 122f);
            UITheme.AddShadow(gate, new Color(0.04f, 0.04f, 0.08f, 0.52f), new Vector2(0f, -8f));

            GameObject badgeL = UITheme.CreateImageObject("AccentDotL", gate.transform, starSp ?? UITheme.FallbackCircleSprite, chapterUnlocked ? info.accentColor : UITheme.LockedSlate, sliced: false, raycastTarget: false);
            RectTransform blr = badgeL.GetComponent<RectTransform>();
            blr.anchorMin = blr.anchorMax = new Vector2(0f, 0.5f);
            blr.anchoredPosition = new Vector2(54f, 0f);
            blr.sizeDelta = new Vector2(52f, 52f);
            badgeL.GetComponent<Image>().preserveAspect = true;

            GameObject badgeR = UITheme.CreateImageObject("AccentDotR", gate.transform, starSp ?? UITheme.FallbackCircleSprite, chapterUnlocked ? info.accentColor : UITheme.LockedSlate, sliced: false, raycastTarget: false);
            RectTransform brr = badgeR.GetComponent<RectTransform>();
            brr.anchorMin = brr.anchorMax = new Vector2(1f, 0.5f);
            brr.anchoredPosition = new Vector2(-54f, 0f);
            brr.sizeDelta = new Vector2(52f, 52f);
            badgeR.GetComponent<Image>().preserveAspect = true;

            TextMeshProUGUI titleTxt = UITheme.CreateText("ChapterTitle", gate.transform, $"CHƯƠNG {c + 1}  •  {info.chapterTitle}", 30f, info.accentColor);
            RectTransform tRect = titleTxt.rectTransform;
            tRect.anchorMin = new Vector2(0f, 0.48f);
            tRect.anchorMax = new Vector2(1f, 0.96f);
            tRect.offsetMin = new Vector2(92f, 0f);
            tRect.offsetMax = new Vector2(-92f, -4f);
            UITheme.AddShadow(titleTxt.gameObject, new Color(0f, 0f, 0f, 0.78f), new Vector2(2f, -2f));

            string progText = chapterUnlocked
                ? $"Màn {chapterStart + 1}-{chapterStart + 10}   •   Đã qua {doneInChapter}/10   •   {starsInChapter}/30 sao"
                : $"Màn {chapterStart + 1}-{chapterStart + 10}   •   Chưa mở khóa";
            TextMeshProUGUI subTxt = UITheme.CreateText("ChapterSub", gate.transform, progText, 24f, UITheme.GoldSoft);
            RectTransform sRect = subTxt.rectTransform;
            sRect.anchorMin = new Vector2(0f, 0.06f);
            sRect.anchorMax = new Vector2(1f, 0.48f);
            sRect.offsetMin = new Vector2(92f, 4f);
            sRect.offsetMax = new Vector2(-92f, 0f);
        }
    }

    void ApplyLevelNodeStyle(Button button, int index, int unlockedLevel)
    {
        string mode = (index >= 0 && index < loadedLevels.Count && !string.IsNullOrEmpty(loadedLevels[index].mode))
            ? loadedLevels[index].mode
            : "normal";

        bool isBoss = mode == "boss" || ((index + 1) % LevelsPerChapter == 0);
        bool isCleared = index < unlockedLevel;
        bool isCurrent = index == unlockedLevel;

        float nodeSize = isBoss ? 144f : (isCurrent ? 138f : (isCleared ? 124f : 116f));
        RectTransform rect = button.GetComponent<RectTransform>();
        if (rect != null) rect.sizeDelta = new Vector2(nodeSize, nodeSize);

        UITheme.AddShadow(button.gameObject, new Color(0.06f, 0.04f, 0.02f, 0.50f), new Vector2(0f, -8f));

        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            UITheme.ApplyCleanFont(label);
            UITheme.Stretch(label.rectTransform, 8f);
            label.text = (index + 1).ToString();
            label.fontSize = isBoss ? 44f : 40f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        Image img = button.GetComponent<Image>();

        if (!isCleared && !isCurrent)
        {
            if (img != null)
            {
                img.sprite = UITheme.LoadProSprite("node_locked") ?? UITheme.FallbackCircleSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            if (label != null) label.color = new Color(0.90f, 0.93f, 0.98f, 0.85f);

            Sprite lockSp = UITheme.LoadProSprite("icon_lock");
            if (lockSp != null && button.transform.Find("LockIcon") == null)
            {
                GameObject lockObj = UITheme.CreateImageObject("LockIcon", button.transform, lockSp, new Color(1f, 1f, 1f, 0.94f), sliced: false, raycastTarget: false);
                RectTransform lRect = lockObj.GetComponent<RectTransform>();
                lRect.anchorMin = lRect.anchorMax = new Vector2(1f, 0f);
                lRect.pivot = new Vector2(0.5f, 0.5f);
                lRect.anchoredPosition = new Vector2(-12f, 12f);
                lRect.sizeDelta = new Vector2(38f, 38f);
                lockObj.GetComponent<Image>().preserveAspect = true;
            }
            return;
        }

        if (isCurrent)
        {
            if (img != null)
            {
                img.sprite = UITheme.LoadProSprite(isBoss ? "node_boss" : "node_current") ?? UITheme.FallbackCircleSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            if (label != null)
            {
                label.color = isBoss ? Color.white : UITheme.WoodDark;
                UITheme.AddShadow(label.gameObject, new Color(0f, 0f, 0f, isBoss ? 0.65f : 0.25f), new Vector2(0f, -2f));
            }
            if (button.transform.Find("CurrentHalo") == null)
            {
                GameObject halo = UITheme.CreateImageObject("CurrentHalo", button.transform, UITheme.RingSprite, new Color(1f, 0.92f, 0.36f, 0.92f), sliced: false, raycastTarget: false);
                UITheme.Stretch(halo.GetComponent<RectTransform>(), -20f);
                halo.transform.SetAsFirstSibling();
            }
        }
        else // Cleared
        {
            if (img != null)
            {
                img.sprite = UITheme.LoadProSprite(isBoss ? "node_boss" : "node_done") ?? UITheme.FallbackCircleSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            if (label != null)
            {
                label.color = Color.white;
                UITheme.AddShadow(label.gameObject, new Color(0.02f, 0.16f, 0.08f, 0.78f), new Vector2(2f, -2f));
            }

            if (button.transform.Find("StarsRow") == null)
            {
                int stars = PlayerProfile.GetLevelStars(index);
                Sprite fullSt = UITheme.LoadProSprite("icon_star");
                Sprite emptySt = UITheme.LoadProSprite("icon_star_empty") ?? fullSt;

                GameObject row = new GameObject("StarsRow", typeof(RectTransform));
                row.transform.SetParent(button.transform, false);
                RectTransform rr = row.GetComponent<RectTransform>();
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
                rr.pivot = new Vector2(0.5f, 0.5f);
                rr.anchoredPosition = new Vector2(0f, -14f);
                rr.sizeDelta = new Vector2(94f, 28f);

                for (int s = 0; s < 3; s++)
                {
                    bool earned = s < stars;
                    GameObject stObj = UITheme.CreateImageObject($"Star_{s}", row.transform, earned ? fullSt : emptySt, Color.white, sliced: false, raycastTarget: false);
                    RectTransform sr = stObj.GetComponent<RectTransform>();
                    sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
                    sr.anchoredPosition = new Vector2((s - 1) * 28f, s == 1 ? -3f : 0f);
                    sr.sizeDelta = new Vector2(26f, 26f);
                    stObj.GetComponent<Image>().preserveAspect = true;
                }
            }
        }

        if (mode != "normal" && button.transform.Find("ModeBadge") == null)
        {
            string tag = mode == "frost" ? "BĂNG" : (mode == "timed" ? "GIỜ" : (mode == "blitz" ? "TỐC" : (mode == "golden" ? "VÀNG" : "BOSS")));
            string bgName = mode == "timed" ? "btn_coral_pill"
                : (mode == "frost" ? "btn_sky_pill"
                : (mode == "blitz" ? "btn_emerald_pill"
                : (mode == "golden" ? "btn_gold_ribbon" : "btn_sky_pill")));
            Sprite mSp = UITheme.LoadProSprite(bgName) ?? UITheme.FallbackRoundedSprite;
            GameObject badge = UITheme.CreateImageObject("ModeBadge", button.transform, mSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform br = badge.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(0f, 8f);
            br.sizeDelta = new Vector2(88f, 32f);

            TextMeshProUGUI mt = UITheme.CreateText("ModeBadgeTxt", badge.transform, tag, 18f, mode == "golden" ? UITheme.WoodDark : Color.white);
            UITheme.Stretch(mt.rectTransform, 2f);
        }

        UITheme.AttachButtonJuice(button.gameObject, 0.90f);
    }

    IEnumerator PulseCurrentLevelButton(Transform target)
    {
        Vector3 baseScale = target.localScale;
        UIButtonJuice juice = target.GetComponent<UIButtonJuice>();
        while (target != null)
        {
            if (juice == null || !juice.IsPressed)
            {
                float mult = 1.04f + 0.07f * Mathf.Sin(Time.unscaledTime * 3.8f);
                target.localScale = baseScale * mult;
                if (juice != null) juice.UpdateRestScale(baseScale);
            }
            yield return null;
        }
    }

    void CreateMapChrome(int unlockedLevel, int currentLevelIndex)
    {
        if (mainCanvas == null) return;
        float topOffset = UITheme.GetSafeTopOffset(mainCanvas);
        float bottomOffset = UITheme.GetSafeBottomOffset(mainCanvas);

        if (mainCanvas.transform.Find("MapVignette") == null)
        {
            GameObject vig = UITheme.CreateImageObject("MapVignette", mainCanvas.transform, UITheme.VignetteSprite, Color.white, sliced: false, raycastTarget: false);
            UITheme.Stretch(vig.GetComponent<RectTransform>());
        }

        if (mainCanvas.transform.Find("MapBackButton") == null)
        {
            Sprite homeSp = UITheme.LoadProSprite("btn_circle_home") ?? UITheme.FallbackCircleSprite;
            GameObject backObj = UITheme.CreateImageObject("MapBackButton", mainCanvas.transform, homeSp, Color.white, sliced: false, raycastTarget: true);
            RectTransform backRect = backObj.GetComponent<RectTransform>();
            backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(26f, -26f - topOffset);
            backRect.sizeDelta = new Vector2(102f, 102f);
            backObj.GetComponent<Image>().preserveAspect = true;
            UITheme.AddShadow(backObj, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -6f));

            Button backBtn = backObj.AddComponent<Button>();
            backBtn.targetGraphic = backObj.GetComponent<Image>();
            backBtn.onClick.AddListener(BackToMenu);
            UITheme.AttachButtonJuice(backObj, 0.90f);
        }

        if (mainCanvas.transform.Find("MapHeaderPill") == null)
        {
            Sprite headerSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject header = UITheme.CreateImageObject("MapHeaderPill", mainCanvas.transform, headerSp, Color.white, sliced: true, raycastTarget: false);
            RectTransform hRect = header.GetComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0f, 1f);
            hRect.anchorMax = new Vector2(1f, 1f);
            hRect.pivot = new Vector2(0.5f, 1f);
            hRect.offsetMin = new Vector2(142f, -128f - topOffset);
            hRect.offsetMax = new Vector2(-156f, -26f - topOffset);
            UITheme.AddShadow(header, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -6f));

            TextMeshProUGUI titleTxt = UITheme.CreateText("Title", header.transform, "HÀNH TRÌNH 8 CHƯƠNG", 29f, Color.white);
            RectTransform tRect = titleTxt.rectTransform;
            tRect.anchorMin = new Vector2(0f, 0.48f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.offsetMin = new Vector2(14f, 0f);
            tRect.offsetMax = new Vector2(-14f, -6f);
            UITheme.AddShadow(titleTxt.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -2f));

            headerStatsText = UITheme.CreateText("Subtitle", header.transform, "", 23f, UITheme.GoldSoft);
            RectTransform sRect = headerStatsText.rectTransform;
            sRect.anchorMin = new Vector2(0f, 0f);
            sRect.anchorMax = new Vector2(1f, 0.50f);
            sRect.offsetMin = new Vector2(14f, 6f);
            sRect.offsetMax = new Vector2(-14f, 0f);
        }

        if (mainCanvas.transform.Find("StarChestButton") == null)
        {
            Sprite pillSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
            GameObject chestObj = UITheme.CreateImageObject("StarChestButton", mainCanvas.transform, pillSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform cRect = chestObj.GetComponent<RectTransform>();
            cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 1f);
            cRect.pivot = new Vector2(1f, 1f);
            cRect.anchoredPosition = new Vector2(-26f, -26f - topOffset);
            cRect.sizeDelta = new Vector2(116f, 102f);
            UITheme.AddShadow(chestObj, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -6f));

            Button chestBtn = chestObj.AddComponent<Button>();
            chestBtn.targetGraphic = chestObj.GetComponent<Image>();
            chestBtn.onClick.AddListener(OnStarChestClicked);
            UITheme.AttachButtonJuice(chestObj, 0.90f);
            chestButtonTransform = chestObj.transform;

            Sprite chestSp = UITheme.LoadProSprite("icon_chest");
            GameObject ic = UITheme.CreateImageObject("ChestIcon", chestObj.transform, chestSp ?? UITheme.FallbackRoundedSprite, Color.white, sliced: false, raycastTarget: false);
            RectTransform ir = ic.GetComponent<RectTransform>();
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.62f);
            ir.sizeDelta = new Vector2(54f, 54f);
            ic.GetComponent<Image>().preserveAspect = true;

            chestBadgeText = UITheme.CreateText("ChestProgress", chestObj.transform, "", 20f, UITheme.GoldSoft);
            RectTransform br = chestBadgeText.rectTransform;
            br.anchorMin = new Vector2(0f, 0f);
            br.anchorMax = new Vector2(1f, 0.36f);
            br.offsetMin = new Vector2(4f, 4f);
            br.offsetMax = new Vector2(-4f, 0f);
        }

        RefreshMapHeaderAndChest();
        CreateChapterQuickTabs(topOffset);
        CreateMapToast();

        if (mainCanvas.transform.Find("QuickPlayButton") == null && levelButtons.Length > 0)
        {
            Sprite emSp = UITheme.LoadProSprite("btn_hero_play") ?? UITheme.LoadProSprite("btn_emerald_pill") ?? UITheme.FallbackRoundedSprite;
            GameObject cta = UITheme.CreateImageObject("QuickPlayButton", mainCanvas.transform, emSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform cRect = cta.GetComponent<RectTransform>();
            cRect.anchorMin = cRect.anchorMax = new Vector2(0.5f, 0f);
            cRect.pivot = new Vector2(0.5f, 0.5f);
            cRect.anchoredPosition = new Vector2(-132f, 100f + bottomOffset);
            cRect.sizeDelta = new Vector2(510f, 114f);
            UITheme.AddShadow(cta, new Color(0.03f, 0.16f, 0.08f, 0.54f), new Vector2(0f, -8f));

            Button ctaBtn = cta.AddComponent<Button>();
            ctaBtn.targetGraphic = cta.GetComponent<Image>();
            int playIndex = currentLevelIndex;
            ctaBtn.onClick.AddListener(() => SelectLevel(playIndex));
            UITheme.AttachButtonJuice(cta, 0.93f);

            Sprite playIcon = UITheme.LoadProSprite("icon_play_inline");
            if (playIcon != null)
            {
                GameObject ic = UITheme.CreateImageObject("PlayIcon", cta.transform, playIcon, Color.white, sliced: false, raycastTarget: false);
                RectTransform ir = ic.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(54f, 3f);
                ir.sizeDelta = new Vector2(38f, 38f);
                ic.GetComponent<Image>().preserveAspect = true;
            }

            TextMeshProUGUI ctaTxt = UITheme.CreateText("QuickPlayText", cta.transform, $"CHƠI NGAY  •  MÀN {playIndex + 1}", 31f, Color.white);
            ctaTxt.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform txtRect = ctaTxt.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(68f, 10f);
            txtRect.offsetMax = new Vector2(-20f, -4f);
            UITheme.AddShadow(ctaTxt.gameObject, new Color(0.04f, 0.24f, 0.10f, 0.80f), new Vector2(2f, -3f));

            // Nút Chế độ Vô Tận cạnh nút Chơi Ngay
            Sprite goldSp = UITheme.LoadProSprite("btn_gold_ribbon") ?? UITheme.FallbackRoundedSprite;
            GameObject endObj = UITheme.CreateImageObject("EndlessModeButton", mainCanvas.transform, goldSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform eRect = endObj.GetComponent<RectTransform>();
            eRect.anchorMin = eRect.anchorMax = new Vector2(0.5f, 0f);
            eRect.pivot = new Vector2(0.5f, 0.5f);
            eRect.anchoredPosition = new Vector2(276f, 100f + bottomOffset);
            eRect.sizeDelta = new Vector2(268f, 114f);
            UITheme.AddShadow(endObj, new Color(0.20f, 0.10f, 0.02f, 0.48f), new Vector2(0f, -8f));

            Button endBtn = endObj.AddComponent<Button>();
            endBtn.targetGraphic = endObj.GetComponent<Image>();
            endBtn.onClick.AddListener(LaunchEndlessMode);
            UITheme.AttachButtonJuice(endObj, 0.93f);

            TextMeshProUGUI endTxt = UITheme.CreateText("EndlessTxt", endObj.transform, "VÔ TẬN", 31f, UITheme.WoodDark);
            UITheme.Stretch(endTxt.rectTransform, 10f);
        }
    }

    void RefreshMapHeaderAndChest()
    {
        int completed = Mathf.Clamp(currentUnlockedLevel, 0, levelButtons.Length);
        int totalStars = PlayerProfile.GetTotalStars(levelButtons.Length);
        int maxStars = levelButtons.Length * 3;
        int coins = PlayerProfile.GetCoins();

        if (headerStatsText != null)
            headerStatsText.text = $"{completed}/{levelButtons.Length} màn  •  {totalStars}/{maxStars} sao  •  {coins} vàng";

        int availChests = PlayerProfile.GetAvailableStarChests();
        int nextMilestone = (PlayerProfile.GetChestsOpenedCount() + 1) * PlayerProfile.StarsPerChest;
        if (chestBadgeText != null)
        {
            if (availChests > 0)
            {
                chestBadgeText.text = availChests > 1 ? $"NHẬN x{availChests}" : "NHẬN +40!";
                chestBadgeText.color = UITheme.Emerald;
            }
            else
            {
                chestBadgeText.text = $"{totalStars}/{nextMilestone} sao";
                chestBadgeText.color = UITheme.GoldSoft;
            }
        }

        if (availChests > 0 && chestButtonTransform != null && chestPulseRoutine == null)
            chestPulseRoutine = StartCoroutine(PulseStarChestRoutine());
        else if (availChests <= 0 && chestPulseRoutine != null)
        {
            StopCoroutine(chestPulseRoutine);
            chestPulseRoutine = null;
            if (chestButtonTransform != null) chestButtonTransform.localScale = Vector3.one;
        }
    }

    IEnumerator PulseStarChestRoutine()
    {
        while (chestButtonTransform != null)
        {
            float s = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f);
            chestButtonTransform.localScale = Vector3.one * s;
            yield return null;
        }
    }

    void OnStarChestClicked()
    {
        int avail = PlayerProfile.GetAvailableStarChests();
        if (avail > 0)
        {
            int reward = PlayerProfile.ClaimNextStarChest();
            if (SoundManager.instance != null) SoundManager.instance.PlayChestOpen();
            GameVFX.SpawnCoinBurst(this, chestButtonTransform != null ? chestButtonTransform.position : Vector3.zero, chestButtonTransform as RectTransform, 7);
            RefreshMapHeaderAndChest();
            ShowMapToast($"Rương Ngôi Sao! +{reward} vàng!", UITheme.GoldSoft);
        }
        else
        {
            int totalStars = PlayerProfile.GetTotalStars(levelButtons.Length);
            int nextGoal = (PlayerProfile.GetChestsOpenedCount() + 1) * PlayerProfile.StarsPerChest;
            int need = Mathf.Max(1, nextGoal - totalStars);
            if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
            ShowMapToast($"Cần thêm {need} sao để mở Rương Ngôi Sao (+40 vàng)!", Color.white);
        }
    }

    void CreateChapterQuickTabs(float topOffset)
    {
        if (mainCanvas.transform.Find("ChapterTabsScroll") != null) return;

        GameObject scrollObj = new GameObject("ChapterTabsScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        scrollObj.layer = mainCanvas.gameObject.layer;
        scrollObj.transform.SetParent(mainCanvas.transform, false);
        Image srBg = scrollObj.GetComponent<Image>();
        srBg.color = new Color(0f, 0f, 0f, 0f);
        srBg.raycastTarget = true;
        RectTransform srRect = scrollObj.GetComponent<RectTransform>();
        srRect.anchorMin = new Vector2(0f, 1f);
        srRect.anchorMax = new Vector2(1f, 1f);
        srRect.pivot = new Vector2(0.5f, 1f);
        srRect.offsetMin = new Vector2(24f, -222f - topOffset);
        srRect.offsetMax = new Vector2(-24f, -142f - topOffset);

        tabScrollRect = scrollObj.GetComponent<ScrollRect>();
        tabScrollRect.horizontal = true;
        tabScrollRect.vertical = false;
        tabScrollRect.movementType = ScrollRect.MovementType.Elastic;
        tabScrollRect.viewport = srRect;

        GameObject tabContent = new GameObject("TabsContent", typeof(RectTransform));
        tabContent.transform.SetParent(scrollObj.transform, false);
        RectTransform tcRect = tabContent.GetComponent<RectTransform>();
        tcRect.anchorMin = new Vector2(0f, 0f);
        tcRect.anchorMax = new Vector2(0f, 1f);
        tcRect.pivot = new Vector2(0f, 0.5f);

        const float tabW = 196f;
        const float tabH = 74f;
        const float gap = 14f;
        tcRect.sizeDelta = new Vector2(TotalChapters * (tabW + gap) - gap + 12f, 0f);
        tcRect.anchoredPosition = Vector2.zero;
        tabScrollRect.content = tcRect;

        chapterTabImages.Clear();
        chapterTabRects.Clear();

        for (int c = 0; c < TotalChapters; c++)
        {
            ChapterInfo info = Chapters[c];
            Sprite tabSp = UITheme.LoadProSprite(info.tabSprite) ?? UITheme.FallbackRoundedSprite;
            GameObject tabObj = UITheme.CreateImageObject($"ChapterTab_{c}", tabContent.transform, tabSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform tr = tabObj.GetComponent<RectTransform>();
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 0.5f);
            tr.pivot = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(tabW * 0.5f + c * (tabW + gap), 0f);
            tr.sizeDelta = new Vector2(tabW, tabH);
            UITheme.AddShadow(tabObj, new Color(0.06f, 0.04f, 0.02f, 0.45f), new Vector2(0f, -5f));

            Button btn = tabObj.AddComponent<Button>();
            btn.targetGraphic = tabObj.GetComponent<Image>();
            int chapterIdx = c;
            btn.onClick.AddListener(() => ScrollToChapter(chapterIdx));
            UITheme.AttachButtonJuice(tabObj, 0.92f);

            Color txtCol = info.lightTextOnTab ? Color.white : UITheme.WoodDark;
            TextMeshProUGUI lbl = UITheme.CreateText("TabLabel", tabObj.transform, info.tabName, 22f, txtCol);
            lbl.lineSpacing = -4f;
            UITheme.Stretch(lbl.rectTransform, 6f);
            if (info.lightTextOnTab)
                UITheme.AddShadow(lbl.gameObject, new Color(0f, 0f, 0f, 0.72f), new Vector2(1.5f, -2f));

            chapterTabImages.Add(tabObj.GetComponent<Image>());
            chapterTabRects.Add(tr);
        }
    }

    void HighlightChapterTab(int chapterIndex)
    {
        activeChapterTab = chapterIndex;
        for (int i = 0; i < chapterTabImages.Count; i++)
        {
            if (chapterTabImages[i] == null) continue;
            bool isActive = (i == chapterIndex);
            bool unlocked = currentUnlockedLevel >= i * LevelsPerChapter;
            chapterTabImages[i].color = isActive
                ? Color.white
                : (unlocked ? new Color(0.84f, 0.84f, 0.84f, 0.88f) : new Color(0.60f, 0.64f, 0.70f, 0.78f));
            if (chapterTabRects[i] != null)
            {
                Vector3 targetScale = isActive ? Vector3.one * 1.05f : Vector3.one * 0.95f;
                chapterTabRects[i].localScale = targetScale;
                UIButtonJuice juice = chapterTabRects[i].GetComponent<UIButtonJuice>();
                if (juice != null) juice.UpdateRestScale(targetScale);
            }
        }

        if (tabScrollRect != null && TotalChapters > 1)
            tabScrollRect.horizontalNormalizedPosition = Mathf.Clamp01(chapterIndex / (float)(TotalChapters - 1));
    }

    public void ScrollToChapter(int chapterIndex)
    {
        if (mapScrollRect == null || chapterIndex < 0 || chapterIndex >= TotalChapters) return;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();

        HighlightChapterTab(chapterIndex);
        if (ambientEffect != null) ambientEffect.SetTheme((AmbientEffectUI.Theme)chapterIndex);

        float viewportH = mapScrollRect.viewport != null ? mapScrollRect.viewport.rect.height : 1920f;
        float scrollable = Mathf.Max(1f, MapHeight - viewportH);
        float focusY = BottomMapPadding + chapterIndex * ChapterHeight + ChapterHeight * 0.44f;
        float targetNorm = Mathf.Clamp01((focusY - viewportH * 0.5f) / scrollable);

        if (scrollAnimRoutine != null) StopCoroutine(scrollAnimRoutine);
        scrollAnimRoutine = StartCoroutine(SmoothScrollToNormalizedY(targetNorm));
    }

    IEnumerator SmoothScrollToNormalizedY(float targetY)
    {
        mapScrollRect.velocity = Vector2.zero;
        float startY = mapScrollRect.verticalNormalizedPosition;
        float elapsed = 0f;
        float duration = 0.42f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            mapScrollRect.verticalNormalizedPosition = Mathf.Lerp(startY, targetY, t);
            yield return null;
        }
        mapScrollRect.verticalNormalizedPosition = targetY;
        mapScrollRect.velocity = Vector2.zero;
        scrollAnimRoutine = null;
    }

    IEnumerator SnapToLevelCoroutine(int levelIndex)
    {
        mapScrollRect.velocity = Vector2.zero;
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();

        float viewportH = mapScrollRect.viewport != null ? mapScrollRect.viewport.rect.height : 1920f;
        float scrollableH = Mathf.Max(1f, MapHeight - viewportH);
        float levelY = GetNodePosition(levelIndex).y;
        float normY = Mathf.Clamp01((levelY - viewportH * 0.46f) / scrollableH);

        mapScrollRect.verticalNormalizedPosition = normY;
        mapScrollRect.velocity = Vector2.zero;
    }

    void CreateMapToast()
    {
        if (mainCanvas == null || mainCanvas.transform.Find("MapToast") != null) return;
        Sprite toastSp = UITheme.LoadProSprite("panel_glass_header") ?? UITheme.FallbackRoundedSprite;
        GameObject toast = UITheme.CreateImageObject("MapToast", mainCanvas.transform, toastSp, Color.white, sliced: true, raycastTarget: false);
        RectTransform rt = toast.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 160f);
        rt.sizeDelta = new Vector2(760f, 88f);
        UITheme.AddShadow(toast, new Color(0f, 0f, 0f, 0.46f), new Vector2(0f, -6f));

        mapToastGroup = toast.AddComponent<CanvasGroup>();
        mapToastGroup.alpha = 0f;
        mapToastGroup.blocksRaycasts = false;
        mapToastText = UITheme.CreateText("ToastText", toast.transform, "", 28f, UITheme.GoldSoft);
        UITheme.Stretch(mapToastText.rectTransform, 14f);
    }

    void ShowMapToast(string msg, Color color)
    {
        if (mapToastText == null || mapToastGroup == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ShowToastRoutine(msg, color));
    }

    IEnumerator ShowToastRoutine(string msg, Color color)
    {
        mapToastText.text = msg;
        mapToastText.color = color;
        mapToastGroup.transform.SetAsLastSibling();
        mapToastGroup.alpha = 0f;
        float e = 0f;
        while (e < 0.16f)
        {
            e += Time.unscaledDeltaTime;
            mapToastGroup.alpha = Mathf.Clamp01(e / 0.16f);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.6f);
        e = 0f;
        while (e < 0.25f)
        {
            e += Time.unscaledDeltaTime;
            mapToastGroup.alpha = 1f - Mathf.Clamp01(e / 0.25f);
            yield return null;
        }
        mapToastGroup.alpha = 0f;
        toastRoutine = null;
    }

    public void LaunchEndlessMode()
    {
        if (changingScene) return;
        changingScene = true;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Gameplay");
    }

    public void SelectLevel(int levelIndex)
    {
        if (changingScene || levelIndex < 0 || levelIndex >= PlayerProfile.TotalGameLevels ||
            levelIndex > currentUnlockedLevel) return;
        changingScene = true;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        PlayerPrefs.SetInt(PlayerProfile.KeyIsDailyRun, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyIsEndlessRun, 0);
        PlayerPrefs.SetInt("SelectedLevel", levelIndex);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Gameplay");
    }

    public void BackToMenu()
    {
        if (changingScene) return;
        changingScene = true;
        if (SoundManager.instance != null) SoundManager.instance.PlaySelect();
        SceneManager.LoadScene("MainMenu");
    }
}
