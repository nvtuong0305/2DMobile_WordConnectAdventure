using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight Canvas UI ambient particle system (20 pooled soft radial sprites)
/// providing non-distracting seasonal atmosphere without ParticleSystem sorting issues.
/// </summary>
public class AmbientEffectUI : MonoBehaviour
{
    public enum Theme
    {
        MainMenuPetals = -1,
        WinterSnow = 0,
        DesertHeat = 1,
        ForestFireflies = 2,
        VolcanoSparks = 3,
        OceanBubbles = 4,
        CosmosStars = 5,
        SakuraBlossoms = 6,
        SkyFeathers = 7
    }

    private class ParticleItem
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float phase;
        public float freq;
        public float swayAmp;
        public float baseAlpha;
        public float baseSize;
        public bool twinkleOnly;
    }

    private readonly List<ParticleItem> pool = new List<ParticleItem>();
    private Theme activeTheme = Theme.WinterSnow;
    private RectTransform containerRect;
    private bool initialized;

    public static AmbientEffectUI Attach(Transform canvasRoot, Theme initialTheme)
    {
        if (canvasRoot == null) return null;
        Transform existing = canvasRoot.Find("AmbientEffectLayer");
        AmbientEffectUI comp;
        if (existing != null)
        {
            comp = existing.GetComponent<AmbientEffectUI>() ?? existing.gameObject.AddComponent<AmbientEffectUI>();
        }
        else
        {
            GameObject go = new GameObject("AmbientEffectLayer", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            UITheme.Stretch(go.GetComponent<RectTransform>());
            // Place directly above Background if present, below HUD/boards
            Transform bg = canvasRoot.Find("Background");
            if (bg != null) go.transform.SetSiblingIndex(bg.GetSiblingIndex() + 1);
            else go.transform.SetSiblingIndex(1);
            comp = go.AddComponent<AmbientEffectUI>();
        }
        comp.Initialize();
        comp.SetTheme(initialTheme);
        return comp;
    }

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        containerRect = GetComponent<RectTransform>();
        Sprite softSprite = UITheme.LoadProSprite("particle_soft");

        for (int i = 0; i < 20; i++)
        {
            GameObject dot = UITheme.CreateImageObject($"Particle_{i}", transform, softSprite, Color.white, false, false);
            RectTransform rt = dot.GetComponent<RectTransform>();
            Image img = dot.GetComponent<Image>();

            var item = new ParticleItem
            {
                rect = rt,
                image = img,
                phase = Random.Range(0f, Mathf.PI * 2f),
                freq = Random.Range(0.7f, 1.8f),
                swayAmp = Random.Range(14f, 42f),
                baseSize = Random.Range(10f, 24f)
            };
            rt.anchoredPosition = new Vector2(Random.Range(-540f, 540f), Random.Range(-960f, 960f));
            rt.sizeDelta = Vector2.one * item.baseSize;
            pool.Add(item);
        }
    }

    public void SetTheme(Theme theme)
    {
        Initialize();
        activeTheme = theme;

        for (int i = 0; i < pool.Count; i++)
        {
            ParticleItem p = pool[i];
            p.twinkleOnly = false;
            switch (theme)
            {
                case Theme.MainMenuPetals:
                    p.image.color = i % 2 == 0
                        ? new Color(1f, 0.86f, 0.88f, 1f)
                        : new Color(1f, 0.96f, 0.78f, 1f);
                    p.velocity = new Vector2(Random.Range(16f, 36f), Random.Range(-55f, -28f));
                    p.baseAlpha = Random.Range(0.28f, 0.52f);
                    p.baseSize = Random.Range(12f, 24f);
                    break;

                case Theme.WinterSnow:
                    p.image.color = new Color(0.95f, 0.98f, 1f, 1f);
                    p.velocity = new Vector2(Random.Range(-14f, 14f), Random.Range(-68f, -34f));
                    p.baseAlpha = Random.Range(0.26f, 0.56f);
                    p.baseSize = Random.Range(10f, 22f);
                    break;

                case Theme.DesertHeat:
                    p.image.color = new Color(1f, 0.86f, 0.52f, 1f);
                    p.velocity = new Vector2(Random.Range(35f, 75f), Random.Range(14f, 34f));
                    p.baseAlpha = Random.Range(0.18f, 0.36f);
                    p.baseSize = Random.Range(10f, 20f);
                    break;

                case Theme.ForestFireflies:
                    p.image.color = i % 2 == 0
                        ? new Color(0.68f, 1f, 0.45f, 1f)
                        : new Color(1f, 0.94f, 0.52f, 1f);
                    p.velocity = new Vector2(Random.Range(-18f, 18f), Random.Range(12f, 28f));
                    p.baseAlpha = Random.Range(0.28f, 0.58f);
                    p.baseSize = Random.Range(12f, 22f);
                    break;

                case Theme.VolcanoSparks:
                    p.image.color = i % 2 == 0
                        ? new Color(1f, 0.52f, 0.22f, 1f)
                        : new Color(1f, 0.82f, 0.34f, 1f);
                    p.velocity = new Vector2(Random.Range(-16f, 16f), Random.Range(50f, 95f));
                    p.baseAlpha = Random.Range(0.28f, 0.56f);
                    p.baseSize = Random.Range(8f, 18f);
                    break;

                case Theme.OceanBubbles:
                    p.image.color = new Color(0.76f, 0.96f, 1f, 1f);
                    p.velocity = new Vector2(Random.Range(-8f, 8f), Random.Range(42f, 78f));
                    p.baseAlpha = Random.Range(0.20f, 0.42f);
                    p.baseSize = Random.Range(12f, 26f);
                    break;

                case Theme.CosmosStars:
                    p.image.color = i % 3 == 0
                        ? new Color(0.82f, 0.88f, 1f, 1f)
                        : new Color(1f, 0.94f, 0.78f, 1f);
                    p.velocity = Vector2.zero;
                    p.baseAlpha = Random.Range(0.22f, 0.58f);
                    p.baseSize = Random.Range(8f, 18f);
                    p.twinkleOnly = true;
                    break;

                case Theme.SakuraBlossoms:
                    p.image.color = i % 2 == 0
                        ? new Color(1f, 0.78f, 0.86f, 1f)
                        : new Color(1f, 0.90f, 0.94f, 1f);
                    p.velocity = new Vector2(Random.Range(22f, 44f), Random.Range(-56f, -30f));
                    p.baseAlpha = Random.Range(0.32f, 0.60f);
                    p.baseSize = Random.Range(12f, 22f);
                    break;

                case Theme.SkyFeathers:
                    p.image.color = i % 2 == 0
                        ? new Color(1f, 0.96f, 0.82f, 1f)
                        : new Color(0.84f, 0.94f, 1f, 1f);
                    p.velocity = new Vector2(Random.Range(-12f, 16f), Random.Range(14f, 34f));
                    p.baseAlpha = Random.Range(0.24f, 0.50f);
                    p.baseSize = Random.Range(12f, 24f);
                    break;
            }
            p.rect.sizeDelta = Vector2.one * p.baseSize;
        }
    }

    private void Update()
    {
        if (!initialized || pool.Count == 0) return;

        float dt = Time.deltaTime;
        float t = Time.time;
        float halfW = containerRect != null && containerRect.rect.width > 100f ? containerRect.rect.width * 0.54f : 580f;
        float halfH = containerRect != null && containerRect.rect.height > 100f ? containerRect.rect.height * 0.54f : 1020f;

        for (int i = 0; i < pool.Count; i++)
        {
            ParticleItem p = pool[i];
            Vector2 pos = p.rect.anchoredPosition;

            if (!p.twinkleOnly)
            {
                pos += p.velocity * dt;
                pos.x += Mathf.Sin(t * p.freq + p.phase) * p.swayAmp * dt;

                if (pos.y < -halfH) pos.y = halfH;
                else if (pos.y > halfH) pos.y = -halfH;

                if (pos.x < -halfW) pos.x = halfW;
                else if (pos.x > halfW) pos.x = -halfW;

                p.rect.anchoredPosition = pos;
            }

            float pulse = 0.55f + 0.45f * Mathf.Sin(t * p.freq * 1.4f + p.phase);
            Color c = p.image.color;
            c.a = p.baseAlpha * pulse;
            p.image.color = c;
        }
    }
}
