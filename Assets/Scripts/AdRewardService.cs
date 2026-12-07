using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Commercial-ready Rewarded Ad adapter with daily cap enforcement (8/day).
/// Wire ExternalRewardedAdHandler to your AdMob / Unity LevelPlay SDK on store release;
/// runs a clean 2-second test preview overlay automatically when no external SDK is attached.
/// </summary>
public static class AdRewardService
{
    public const int MaxDailyAds = 8;
    public const string KeyAdDate = "RewardAdDate";
    public const string KeyAdCount = "RewardAdCount";

    /// <summary>
    /// Hook signature: (placementId, onRewarded, onClosedOrFailed).
    /// Leave null in development builds to use the safe 2s preview simulation.
    /// </summary>
    public static Action<string, Action, Action> ExternalRewardedAdHandler;

    private static MonoBehaviour previewHost;
    private static bool isWaitingForProvider;

    public static bool IsAvailable
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return ExternalRewardedAdHandler != null;
#endif
        }
    }

    private static string TodayKey() => DateTime.Now.ToString("yyyy-MM-dd");

    public static int GetAdsWatchedToday()
    {
        if (PlayerPrefs.GetString(KeyAdDate, "") != TodayKey())
            return 0;
        return Mathf.Max(0, PlayerPrefs.GetInt(KeyAdCount, 0));
    }

    public static int RemainingDailyAds()
    {
        return Mathf.Max(0, MaxDailyAds - GetAdsWatchedToday());
    }

    public static bool CanWatchRewardedAd()
    {
        return IsAvailable && previewHost == null && !isWaitingForProvider && RemainingDailyAds() > 0;
    }

    public static void ShowRewardedAd(MonoBehaviour host, string placement, Action onRewarded, Action onClosedOrFailed = null)
    {
        if (!CanWatchRewardedAd())
        {
            onClosedOrFailed?.Invoke();
            return;
        }

        if (ExternalRewardedAdHandler != null)
        {
            bool resolved = false;
            isWaitingForProvider = true;
            ExternalRewardedAdHandler.Invoke(placement, () =>
            {
                if (resolved) return;
                resolved = true;
                isWaitingForProvider = false;
                RecordAdWatched();
                if (host != null) onRewarded?.Invoke();
            }, () =>
            {
                if (resolved) return;
                resolved = true;
                isWaitingForProvider = false;
                if (host != null) onClosedOrFailed?.Invoke();
            });
            return;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (host == null || !host.gameObject.activeInHierarchy)
        {
            onClosedOrFailed?.Invoke();
            return;
        }

        host.StartCoroutine(SimulatedRewardRoutine(host, onRewarded));
#else
        onClosedOrFailed?.Invoke();
#endif
    }

    private static void RecordAdWatched()
    {
        string today = TodayKey();
        if (PlayerPrefs.GetString(KeyAdDate, "") != today)
        {
            PlayerPrefs.SetString(KeyAdDate, today);
            PlayerPrefs.SetInt(KeyAdCount, 1);
        }
        else
        {
            PlayerPrefs.SetInt(KeyAdCount, GetAdsWatchedToday() + 1);
        }
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static IEnumerator SimulatedRewardRoutine(MonoBehaviour host, Action onRewarded)
    {
        previewHost = host;
        Canvas root = UITheme.FindRootCanvas(host);
        GameObject overlay = null;
        Image fillImg = null;
        TextMeshProUGUI statusTxt = null;

        if (root != null)
        {
            overlay = UITheme.CreateImageObject("AdPreviewOverlay", root.transform, null, new Color(0.02f, 0.05f, 0.10f, 0.88f), sliced: false, raycastTarget: true);
            UITheme.Stretch(overlay.GetComponent<RectTransform>());
            overlay.transform.SetAsLastSibling();

            Sprite cardSp = UITheme.LoadProSprite("panel_cute_card") ?? UITheme.FallbackRoundedSprite;
            GameObject card = UITheme.CreateImageObject("AdCard", overlay.transform, cardSp, Color.white, sliced: true, raycastTarget: true);
            RectTransform cr = card.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(760f, 440f);
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -12f));

            Sprite badgeSp = UITheme.LoadProSprite("icon_ad_play");
            if (badgeSp != null)
            {
                GameObject icon = UITheme.CreateImageObject("AdIcon", card.transform, badgeSp, Color.white, sliced: false, raycastTarget: false);
                RectTransform ir = icon.GetComponent<RectTransform>();
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f);
                ir.anchoredPosition = new Vector2(0f, -92f);
                ir.sizeDelta = new Vector2(96f, 96f);
                icon.GetComponent<Image>().preserveAspect = true;
            }

            statusTxt = UITheme.CreateText("AdStatus", card.transform, "Đang tải phần thưởng...", 32f, UITheme.WoodDark);
            RectTransform sr = statusTxt.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -20f);
            sr.sizeDelta = new Vector2(680f, 90f);

            GameObject track = UITheme.CreateImageObject("Track", card.transform, UITheme.FallbackRoundedSprite, new Color(0.20f, 0.16f, 0.12f, 0.25f), sliced: true, raycastTarget: false);
            RectTransform tr = track.GetComponent<RectTransform>();
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f);
            tr.anchoredPosition = new Vector2(0f, 88f);
            tr.sizeDelta = new Vector2(580f, 34f);

            GameObject fill = UITheme.CreateImageObject("Fill", track.transform, UITheme.FallbackRoundedSprite, UITheme.Emerald, sliced: true, raycastTarget: false);
            UITheme.Stretch(fill.GetComponent<RectTransform>(), 3f);
            fillImg = fill.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
        }

        const float duration = 2.0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            if (fillImg != null) fillImg.fillAmount = p;
            if (statusTxt != null)
            {
                int secLeft = Mathf.Max(1, Mathf.CeilToInt(duration - elapsed));
                statusTxt.text = $"Đang nhận phần thưởng ({secLeft}s)...\n<size=24><color=#6E6557>Quảng cáo mô phỏng trong bản thử</color></size>";
            }
            yield return null;
        }

        if (overlay != null) UnityEngine.Object.Destroy(overlay);
        previewHost = null;
        RecordAdWatched();
        onRewarded?.Invoke();
    }
#endif
}
