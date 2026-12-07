#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Công cụ kiểm thử nhanh dành cho Admin/Developer.
/// Chỉ được biên dịch trong Editor và Development Build.
/// </summary>
public static class AdminTestTools
{
    public static void UnlockAllAndGrantGold(int goldAmount = 9999)
    {
        GrantGold(goldAmount);
        UnlockAllLevelsThreeStars();
        UnlockAllThemesAndTrails();
        SeedSampleVocabulary();
        PlayerPrefs.Save();
    }

    public static void GrantGold(int amount = 5000)
    {
        PlayerProfile.AddCoins(amount);
    }

    public static void UnlockAllLevelsThreeStars()
    {
        PlayerPrefs.SetInt(PlayerProfile.KeyMaxUnlocked, PlayerProfile.TotalGameLevels);
        for (int i = 0; i < PlayerProfile.TotalGameLevels; i++)
            PlayerProfile.SetLevelStars(i, 3);
        PlayerPrefs.Save();
    }

    public static void UnlockAllThemesAndTrails()
    {
        for (int t = 1; t < PlayerProfile.Themes.Length; t++)
            PlayerPrefs.SetInt($"ThemeUnlocked_{t}", 1);
        for (int t = 1; t < PlayerProfile.SwipeTrails.Length; t++)
            PlayerPrefs.SetInt($"TrailUnlocked_{t}", 1);
        PlayerPrefs.Save();
    }

    public static void SeedSampleVocabulary()
    {
        var samples = new List<WordData>
        {
            new WordData { word = "ADVENTURE", meaning = "Cuộc phiêu lưu" },
            new WordData { word = "BLOSSOM", meaning = "Hoa nở" },
            new WordData { word = "COMPASS", meaning = "La bàn" },
            new WordData { word = "DAWN", meaning = "Bình minh" },
            new WordData { word = "EMERALD", meaning = "Ngọc lục bảo" },
            new WordData { word = "FOREST", meaning = "Khu rừng" },
            new WordData { word = "GALAXY", meaning = "Thiên hà" },
            new WordData { word = "HORIZON", meaning = "Đường chân trời" },
            new WordData { word = "ISLAND", meaning = "Hòn đảo" },
            new WordData { word = "JOURNEY", meaning = "Hành trình" },
            new WordData { word = "KINGDOM", meaning = "Vương quốc" },
            new WordData { word = "LANTERN", meaning = "Đèn lồng" },
            new WordData { word = "MIRACLE", meaning = "Phép màu" },
            new WordData { word = "NEBULA", meaning = "Tinh vân" },
            new WordData { word = "PHOENIX", meaning = "Phượng hoàng" },
            new WordData { word = "QUEST", meaning = "Nhiệm vụ" },
            new WordData { word = "RADIANT", meaning = "Rạng rỡ" },
            new WordData { word = "SANCTUARY", meaning = "Thánh địa" },
            new WordData { word = "TREASURE", meaning = "Kho báu" },
            new WordData { word = "VICTORY", meaning = "Chiến thắng" }
        };
        PlayerProfile.RecordVocabWords(samples);

        string[] starSamples = { "ADVENTURE", "COMPASS", "PHOENIX", "TREASURE" };
        foreach (string w in starSamples)
        {
            if (!PlayerProfile.IsVocabStarred(w))
                PlayerProfile.ToggleVocabStarred(w);
        }
    }

    public static void ResetDailyTimersAndTutorial()
    {
        PlayerPrefs.SetString(PlayerProfile.KeyLoginLastDate, "");
        PlayerPrefs.SetString(PlayerProfile.KeyWheelDate, "");
        PlayerPrefs.SetInt(PlayerProfile.KeyWheelFreeUsed, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyWheelAdSpins, 0);
        PlayerPrefs.SetString(PlayerProfile.KeyDailyChallengeDate, "");
        PlayerPrefs.SetString("DailyQuestDate", "");
        PlayerPrefs.SetString(PlayerProfile.KeyQuizDate, "");
        PlayerPrefs.SetInt(PlayerProfile.KeyQuizRewardsToday, 0);
        PlayerPrefs.SetString(AdRewardService.KeyAdDate, "");
        PlayerPrefs.SetInt(AdRewardService.KeyAdCount, 0);
        PlayerPrefs.SetInt(PlayerProfile.KeyTutorialDone, 0);
        PlayerPrefs.Save();
    }
}
#endif
