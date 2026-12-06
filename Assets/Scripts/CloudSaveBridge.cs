using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Portable JSON/Base64 backup-restore bridge with hooks ready for Google Play Games Services
/// Cloud Save integration. Never fails or overwrites valid player state on invalid input.
/// </summary>
public static class CloudSaveBridge
{
    public const string CodePrefix = "WCA1:";

    /// <summary>
    /// Optional external GPGS Cloud Save writer: (jsonPayload, onCompleteSuccess).
    /// </summary>
    public static Action<string, Action<bool>> ExternalCloudSaveHandler;

    /// <summary>
    /// Optional external GPGS Cloud Save reader: (onLoadedJsonOrNull).
    /// </summary>
    public static Action<Action<string>> ExternalCloudLoadHandler;

    [Serializable]
    public class LevelStarPair
    {
        public int levelIndex;
        public int stars;
    }

    [Serializable]
    public class SaveSnapshot
    {
        public int version = 1;
        public int coins;
        public int unlockedLevel;
        public int starChestsOpened;
        public int totalBonusWords;
        public int bestCombo;
        public int bestEndlessStreak;
        public int totalQuizCorrect;
        public int equippedTheme;
        public int equippedTrail;
        public string vocabList;
        public string starredVocab;
        public List<int> unlockedThemes = new List<int>();
        public List<int> unlockedTrails = new List<int>();
        public List<LevelStarPair> levelStars = new List<LevelStarPair>();
    }

    public static SaveSnapshot CaptureSnapshot()
    {
        var snap = new SaveSnapshot
        {
            version = 1,
            coins = PlayerProfile.GetCoins(),
            unlockedLevel = PlayerPrefs.GetInt(PlayerProfile.KeyMaxUnlocked, 0),
            starChestsOpened = PlayerProfile.GetChestsOpenedCount(),
            totalBonusWords = PlayerProfile.GetTotalBonusWords(),
            bestCombo = PlayerProfile.GetBestCombo(),
            bestEndlessStreak = PlayerProfile.GetBestEndlessStreak(),
            totalQuizCorrect = PlayerProfile.GetTotalQuizCorrect(),
            equippedTheme = PlayerProfile.GetEquippedTheme(),
            equippedTrail = PlayerProfile.GetEquippedTrail(),
            vocabList = PlayerPrefs.GetString(PlayerProfile.KeyVocabList, ""),
            starredVocab = PlayerPrefs.GetString(PlayerProfile.KeyStarredVocab, "")
        };

        for (int t = 1; t < PlayerProfile.Themes.Length; t++)
        {
            if (PlayerProfile.IsThemeUnlocked(t))
                snap.unlockedThemes.Add(t);
        }
        for (int t = 1; t < PlayerProfile.SwipeTrails.Length; t++)
        {
            if (PlayerProfile.IsTrailUnlocked(t))
                snap.unlockedTrails.Add(t);
        }

        for (int i = 0; i < PlayerProfile.TotalGameLevels; i++)
        {
            int st = PlayerPrefs.GetInt(PlayerProfile.StarKey(i), 0);
            if (st > 0)
                snap.levelStars.Add(new LevelStarPair { levelIndex = i, stars = Mathf.Clamp(st, 1, 3) });
        }

        return snap;
    }

    public static string ExportSaveCode()
    {
        SaveSnapshot snap = CaptureSnapshot();
        string json = JsonUtility.ToJson(snap);
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        return CodePrefix + Convert.ToBase64String(bytes);
    }

    public static bool ImportSaveCode(string rawCode)
    {
        if (string.IsNullOrWhiteSpace(rawCode)) return false;
        string trimmed = rawCode.Trim();
        if (!trimmed.StartsWith(CodePrefix, StringComparison.Ordinal))
            return false;

        try
        {
            string b64 = trimmed.Substring(CodePrefix.Length);
            byte[] bytes = Convert.FromBase64String(b64);
            string json = Encoding.UTF8.GetString(bytes);
            SaveSnapshot snap = JsonUtility.FromJson<SaveSnapshot>(json);
            if (snap == null || snap.version <= 0) return false;

            ApplySnapshot(snap);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void ApplySnapshot(SaveSnapshot snap)
    {
        if (snap == null) return;

        PlayerPrefs.SetInt(PlayerProfile.KeyCoins, Mathf.Max(0, snap.coins));
        PlayerPrefs.SetInt(PlayerProfile.KeyMaxUnlocked, Mathf.Clamp(snap.unlockedLevel, 0, PlayerProfile.TotalGameLevels));
        PlayerPrefs.SetInt(PlayerProfile.KeyCurrentLevel, Mathf.Clamp(snap.unlockedLevel, 0, PlayerProfile.TotalGameLevels - 1));
        PlayerPrefs.SetInt(PlayerProfile.KeyStarChestsOpened, Mathf.Max(0, snap.starChestsOpened));
        PlayerPrefs.SetInt(PlayerProfile.KeyTotalBonusWords, Mathf.Max(0, snap.totalBonusWords));
        PlayerPrefs.SetInt(PlayerProfile.KeyBestCombo, Mathf.Max(0, snap.bestCombo));
        PlayerPrefs.SetInt(PlayerProfile.KeyBestEndlessStreak, Mathf.Max(0, snap.bestEndlessStreak));
        PlayerPrefs.SetInt(PlayerProfile.KeyTotalQuizCorrect, Mathf.Max(0, snap.totalQuizCorrect));

        if (!string.IsNullOrEmpty(snap.vocabList))
            PlayerPrefs.SetString(PlayerProfile.KeyVocabList, snap.vocabList);
        if (!string.IsNullOrEmpty(snap.starredVocab))
            PlayerPrefs.SetString(PlayerProfile.KeyStarredVocab, snap.starredVocab);

        if (snap.unlockedThemes != null)
        {
            foreach (int t in snap.unlockedThemes)
            {
                if (t > 0 && t < PlayerProfile.Themes.Length)
                    PlayerPrefs.SetInt($"ThemeUnlocked_{t}", 1);
            }
        }
        PlayerProfile.EquipTheme(Mathf.Clamp(snap.equippedTheme, 0, PlayerProfile.Themes.Length - 1));

        if (snap.unlockedTrails != null)
        {
            foreach (int t in snap.unlockedTrails)
            {
                if (t > 0 && t < PlayerProfile.SwipeTrails.Length)
                    PlayerPrefs.SetInt($"TrailUnlocked_{t}", 1);
            }
        }
        PlayerProfile.EquipTrail(Mathf.Clamp(snap.equippedTrail, 0, PlayerProfile.SwipeTrails.Length - 1));

        if (snap.levelStars != null)
        {
            foreach (var pair in snap.levelStars)
            {
                if (pair != null && pair.levelIndex >= 0 && pair.levelIndex < PlayerProfile.TotalGameLevels)
                    PlayerProfile.SetLevelStars(pair.levelIndex, Mathf.Clamp(pair.stars, 1, 3));
            }
        }

        PlayerPrefs.Save();
    }

    public static string BackupToClipboard()
    {
        string code = ExportSaveCode();
        GUIUtility.systemCopyBuffer = code;
        ExternalCloudSaveHandler?.Invoke(code, null);
        return code;
    }

    public static bool RestoreFromClipboard()
    {
        return ImportSaveCode(GUIUtility.systemCopyBuffer);
    }
}
