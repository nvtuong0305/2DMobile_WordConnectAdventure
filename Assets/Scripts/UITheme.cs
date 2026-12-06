using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Hệ thống giao diện, font tiếng Việt chuẩn & bộ sprite ProUI dùng chung cho cả 3 scene
/// (MainMenu, LevelSelection, Gameplay). Đảm bảo hiển thị đồng nhất, sắc nét trên mọi tỉ lệ màn hình.
/// </summary>
public static class UITheme
{
    public static readonly Color CardCream = new Color(1f, 0.97f, 0.90f, 1f);
    public static readonly Color WoodBorder = new Color(0.43f, 0.24f, 0.14f, 1f);
    public static readonly Color WoodDark = new Color(0.25f, 0.14f, 0.08f, 1f);
    public static readonly Color GlassDark = new Color(0.06f, 0.14f, 0.23f, 0.86f);
    public static readonly Color BackdropDim = new Color(0.03f, 0.07f, 0.14f, 0.74f);

    public static readonly Color Emerald = new Color(0.18f, 0.78f, 0.45f, 1f);
    public static readonly Color Gold = new Color(1f, 0.76f, 0.20f, 1f);
    public static readonly Color GoldSoft = new Color(1f, 0.93f, 0.62f, 1f);
    public static readonly Color SkyBlue = new Color(0.20f, 0.64f, 0.90f, 1f);
    public static readonly Color LockedSlate = new Color(0.36f, 0.44f, 0.54f, 0.92f);
    public static readonly Color MutedTint = new Color(0.62f, 0.68f, 0.76f, 0.78f);

    public static readonly Color TileDuplicate = new Color(0.45f, 0.88f, 1f, 1f);
    public static readonly Color Violet = new Color(0.56f, 0.36f, 0.86f, 1f);
    public static readonly Color TextMuted = new Color(0.44f, 0.40f, 0.34f, 1f);

    static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    static TMP_FontAsset cleanFont;
    static Sprite ringSprite;
    static Sprite starSparkSprite;
    static Sprite glowOrbSprite;
    static Sprite vignetteSprite;
    static Sprite fallbackRoundedSprite;
    static Sprite fallbackCircleSprite;

    public static TMP_FontAsset CleanFont
    {
        get
        {
            if (cleanFont == null)
                cleanFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (cleanFont == null)
                cleanFont = TMP_Settings.defaultFontAsset;
            return cleanFont;
        }
    }

    public static Sprite LoadProSprite(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (spriteCache.TryGetValue(spriteName, out Sprite cached) && cached != null)
            return cached;

        Sprite loaded = Resources.Load<Sprite>("ProUI/" + spriteName);
        if (loaded != null)
            spriteCache[spriteName] = loaded;
        return loaded;
    }

    public static Sprite RingSprite
    {
        get
        {
            if (ringSprite == null) ringSprite = CreateRingSprite(160, 12f);
            return ringSprite;
        }
    }

    public static Sprite StarSparkSprite
    {
        get
        {
            if (starSparkSprite == null) starSparkSprite = CreateStarSparkSprite(64);
            return starSparkSprite;
        }
    }

    public static Sprite GlowOrbSprite
    {
        get
        {
            if (glowOrbSprite == null) glowOrbSprite = CreateGlowOrbSprite(96);
            return glowOrbSprite;
        }
    }

    public static Sprite VignetteSprite
    {
        get
        {
            if (vignetteSprite == null) vignetteSprite = CreateVerticalVignetteSprite(4, 256);
            return vignetteSprite;
        }
    }

    public static Sprite FallbackRoundedSprite
    {
        get
        {
            if (fallbackRoundedSprite == null) fallbackRoundedSprite = CreateRoundedSprite(128, 128, 30);
            return fallbackRoundedSprite;
        }
    }

    public static Sprite FallbackCircleSprite
    {
        get
        {
            if (fallbackCircleSprite == null) fallbackCircleSprite = CreateCircleSprite(128);
            return fallbackCircleSprite;
        }
    }

    /// <summary>
    /// Luôn tìm đúng Canvas gốc (Root Canvas) của Scene — tuyệt đối không bao giờ chọn nhầm
    /// Canvas con bị lồng bên trong như FadePanel hay PausePanel khi FindAnyObjectByType chạy ngẫu nhiên!
    /// </summary>
    public static Canvas FindRootCanvas(Component context = null)
    {
        if (context != null)
        {
            Canvas parentCanvas = context.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
                return parentCanvas.rootCanvas;
        }

        Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c != null && c.isRootCanvas && c.transform.parent == null)
                return c;
        }

        foreach (Canvas c in allCanvases)
        {
            if (c != null && c.rootCanvas != null)
                return c.rootCanvas;
        }

        return null;
    }

    /// <summary>
    /// Khóa chiều rộng tham chiếu 1080px (MatchWidth = 0) để giao diện dọc KHÔNG BAO GIỜ bị tràn/đè ngang
    /// trên các màn hình iPhone/Android siêu dài (19.5:9, 20:9).
    /// </summary>
    public static void NormalizeCanvasScaler(Canvas canvas)
    {
        if (canvas == null) return;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
    }

    public static float GetSafeTopOffset(Canvas canvas)
    {
        if (canvas == null || Screen.height <= 0) return 0f;
        float topCutoutPx = Screen.height - (Screen.safeArea.y + Screen.safeArea.height);
        float scaleFactor = canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
        return Mathf.Clamp(topCutoutPx / scaleFactor, 0f, 110f);
    }

    public static float GetSafeBottomOffset(Canvas canvas)
    {
        if (canvas == null || Screen.height <= 0) return 0f;
        float bottomInsetPx = Screen.safeArea.y;
        float scaleFactor = canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
        return Mathf.Clamp(bottomInsetPx / scaleFactor, 0f, 80f);
    }

    /// <summary>
    /// Áp dụng font tiếng Việt đầy đủ dấu (LiberationSans SDF), xóa margin thừa từ Inspector.
    /// </summary>
    public static void ApplyCleanFont(TextMeshProUGUI txt)
    {
        if (txt == null) return;
        TMP_FontAsset font = CleanFont;
        if (font != null)
        {
            txt.font = font;
            if (font.material != null)
                txt.fontSharedMaterial = font.material;
        }
        txt.margin = Vector4.zero;
    }

    public static GameObject CreateImageObject(string name, Transform parent, Sprite sprite, Color color, bool sliced = false, bool raycastTarget = false)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.type = (sliced && sprite != null) ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = raycastTarget;
        return obj;
    }

    public static TextMeshProUGUI CreateText(string name, Transform parent, string value, float size, Color color, FontStyles style = FontStyles.Bold)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI txt = obj.GetComponent<TextMeshProUGUI>();
        ApplyCleanFont(txt);
        txt.text = value;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
        return txt;
    }

    public static Outline AddOutline(GameObject target, Color color, Vector2 distance)
    {
        Outline outline = target.GetComponent<Outline>();
        if (outline == null) outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
        return outline;
    }

    public static Shadow AddShadow(GameObject target, Color color, Vector2 distance)
    {
        Shadow shadow = target.GetComponent<Shadow>();
        if (shadow == null) shadow = target.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
        return shadow;
    }

    public static void Stretch(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    public static void AttachButtonJuice(GameObject target, float pressedFactor = 0.93f)
    {
        if (target == null) return;
        UIButtonJuice juice = target.GetComponent<UIButtonJuice>();
        if (juice == null) juice = target.AddComponent<UIButtonJuice>();
        juice.pressedScaleFactor = pressedFactor;
    }

    static Sprite CreateRoundedSprite(int width, int height, int radius)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (width - 1 - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (height - 1 - radius)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.65f);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    static Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center - 1.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.85f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CreateRingSprite(int size, float thickness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float outerR = center - 1.5f;
        float innerR = outerR - thickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float outerAlpha = Mathf.Clamp01(outerR - dist + 0.85f);
                float innerAlpha = Mathf.Clamp01(dist - innerR + 0.85f);
                float alpha = outerAlpha * innerAlpha;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CreateVerticalVignetteSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            float topFade = Mathf.Clamp01((v - 0.66f) / 0.34f);
            float bottomFade = Mathf.Clamp01((0.30f - v) / 0.30f);
            float alpha = Mathf.Max(topFade * 0.38f, bottomFade * 0.32f);
            byte aByte = (byte)(alpha * 255);
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32(6, 14, 24, aByte);
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CreateStarSparkSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs(x - half) / half;
                float ny = Mathf.Abs(y - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float crossH = Mathf.Exp(-ny * 10.5f) * Mathf.Clamp01(1f - nx);
                float crossV = Mathf.Exp(-nx * 10.5f) * Mathf.Clamp01(1f - ny);
                float core = Mathf.Exp(-r * r * 14f);
                float intensity = Mathf.Clamp01(Mathf.Max(core, (crossH + crossV) * 0.92f) * Mathf.Clamp01(1f - r * 0.95f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(intensity * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CreateGlowOrbSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                float alpha = Mathf.Pow(1f - d, 2.2f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

/// <summary>
/// Tạo cảm giác bấm nút nảy mượt mà cho toàn bộ nút bấm trong game.
/// </summary>
public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScaleFactor = 0.93f;
    public bool IsPressed { get; private set; }
    private Vector3 restScale;
    private bool initialized;
    private Coroutine scaleRoutine;

    void OnEnable()
    {
        IsPressed = false;
        CaptureRestScale();
    }

    public void CaptureRestScale()
    {
        if (!initialized)
        {
            restScale = transform.localScale;
            initialized = true;
        }
    }

    public void UpdateRestScale(Vector3 newScale)
    {
        restScale = newScale;
        initialized = true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Button btn = GetComponent<Button>();
        if (btn != null && !btn.interactable) return;
        IsPressed = true;
        CaptureRestScale();
        AnimateTo(restScale * pressedScaleFactor, 0.07f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        IsPressed = false;
        if (!initialized) return;
        AnimateTo(restScale, 0.11f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsPressed = false;
        if (!initialized) return;
        AnimateTo(restScale, 0.11f);
    }

    void AnimateTo(Vector3 target, float duration)
    {
        if (!gameObject.activeInHierarchy)
        {
            transform.localScale = target;
            return;
        }
        if (scaleRoutine != null) StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(ScaleRoutine(target, duration));
    }

    IEnumerator ScaleRoutine(Vector3 target, float duration)
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.localScale = Vector3.Lerp(start, target, t);
            yield return null;
        }
        transform.localScale = target;
        scaleRoutine = null;
    }
}

/// <summary>
/// Unified New Input System helper (touch, mouse, Android Back) with zero legacy Input dependency.
/// </summary>
public static class GameInput
{
    public static bool IsBackPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public static bool IsPrimaryPointerDownThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
#endif
    }

    public static bool IsPrimaryPointerPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return true;
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            return true;
        return Pointer.current != null && Pointer.current.press.isPressed;
#else
        return Input.GetMouseButton(0) || Input.touchCount > 0;
#endif
    }

    public static bool IsPrimaryPointerReleasedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
            return true;
        return Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0) ||
            (Input.touchCount > 0 && (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(0).phase == TouchPhase.Canceled));
#endif
    }

    public static Vector2 GetPrimaryPointerPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null &&
            (Touchscreen.current.primaryTouch.press.isPressed || Touchscreen.current.primaryTouch.press.wasReleasedThisFrame))
            return Touchscreen.current.primaryTouch.position.ReadValue();
        if (Pointer.current != null)
            return Pointer.current.position.ReadValue();
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
        return Vector2.zero;
#else
        return Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
#endif
    }
}
