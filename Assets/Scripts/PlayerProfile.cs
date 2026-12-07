using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Centralized PlayerPrefs-backed progression, star economy, vocabulary notebook,
/// daily rewards, daily challenge state, and claimable achievements.
/// </summary>
public static class PlayerProfile
{
    public const string KeyCoins = "Coins";
    public const string KeyCurrentLevel = "SelectedLevel";
    public const string KeyMaxUnlocked = "UnlockedLevel";
    public const string KeyStarChestsOpened = "StarChestsOpened";
    public const string KeyVocabList = "LearnedVocabList";
    public const string KeyTotalBonusWords = "TotalBonusWords";
    public const string KeyBestCombo = "BestComboStreak";
    public const string KeyLoginLastDate = "DailyLoginLastDate";
    public const string KeyLoginStreak = "DailyLoginStreak";
    public const string KeyDailyChallengeDate = "DailyChallengeDate";
    public const string KeyDailyProgressDate = "DailyLevelProg_Date";
    public const string KeyIsDailyRun = "IsDailyChallengeRun";
    public const string KeyWheelDate = "LuckyWheelDate";
    public const string KeyWheelFreeUsed = "LuckyWheelFreeUsed";
    public const string KeyWheelAdSpins = "LuckyWheelAdSpins";
    public const string KeyEquippedTheme = "EquippedBoardTheme";
    public const string KeyQuizDate = "VocabQuizDate";
    public const string KeyQuizRewardsToday = "VocabQuizRewardsToday";
    public const string KeyTotalQuizCorrect = "TotalQuizCorrect";
    public const string KeyIsEndlessRun = "IsEndlessModeRun";
    public const string KeyBestEndlessStreak = "BestEndlessStreak";
    public const string KeyTutorialDone = "SwipeTutorialCompleted";
    public const string KeyStarredVocab = "StarredVocabWords";
    public const string KeyEquippedTrail = "EquippedSwipeTrail";

    public const int TotalGameLevels = 80;
    public const int StarsPerChest = 15;
    public const int ChestCoinReward = 40;
    public const int ChapterBossChestCoins = 60;
    public const int MaxWheelAdSpinsPerDay = 2;
    public const int MaxDailyQuizRewards = 5;
    public const int QuizCoinReward = 5;

    [Serializable]
    public class VocabEntry
    {
        public string word;
        public string meaning;
    }

    public struct AchievementInfo
    {
        public string id;
        public string title;
        public string desc;
        public int target;
        public int rewardCoins;
        public Func<int> progressGetter;
    }

    public static readonly int[] DailyLoginRewards = { 15, 25, 35, 50, 65, 85, 120 };

    public static readonly AchievementInfo[] Achievements =
    {
        new AchievementInfo
        {
            id = "ach_first_clear",
            title = "Khởi Đầu Thuận Lợi",
            desc = "Hoàn thành màn chơi đầu tiên",
            target = 1,
            rewardCoins = 20,
            progressGetter = () => GetCompletedLevelsCount()
        },
        new AchievementInfo
        {
            id = "ach_chapter_1",
            title = "Chinh Phục Mùa Đông",
            desc = "Thu thập đủ 15 ngôi sao",
            target = 15,
            rewardCoins = 40,
            progressGetter = () => GetTotalStars()
        },
        new AchievementInfo
        {
            id = "ach_vocab_25",
            title = "Nhà Sưu Tầm Từ Vựng",
            desc = "Lưu 25 từ vựng vào Sổ Tay",
            target = 25,
            rewardCoins = 45,
            progressGetter = () => GetLearnedVocab().Count
        },
        new AchievementInfo
        {
            id = "ach_bonus_15",
            title = "Thợ Săn Từ Phụ",
            desc = "Tìm thấy 15 từ vựng mở rộng",
            target = 15,
            rewardCoins = 50,
            progressGetter = () => GetTotalBonusWords()
        },
        new AchievementInfo
        {
            id = "ach_combo_5",
            title = "Mạch Nối Hoàn Hảo",
            desc = "Đạt chuỗi nối 5 từ liên tiếp",
            target = 5,
            rewardCoins = 35,
            progressGetter = () => GetBestCombo()
        },
        new AchievementInfo
        {
            id = "ach_stars_90",
            title = "Học Giả Huyền Thoại",
            desc = "Đạt mốc 90 ngôi sao hành trình",
            target = 90,
            rewardCoins = 100,
            progressGetter = () => GetTotalStars()
        }
    };

    // ==================== COINS ====================
    public static int GetCoins(int defaultCoins = 100)
    {
        if (!PlayerPrefs.HasKey(KeyCoins))
        {
            PlayerPrefs.SetInt(KeyCoins, defaultCoins);
            PlayerPrefs.Save();
        }
        return PlayerPrefs.GetInt(KeyCoins, defaultCoins);
    }

    public static void AddCoins(int amount)
    {
        int current = GetCoins();
        PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, current + amount));
        PlayerPrefs.Save();
    }

    public static bool SpendCoins(int amount)
    {
        int current = GetCoins();
        if (current < amount) return false;
        PlayerPrefs.SetInt(KeyCoins, current - amount);
        PlayerPrefs.Save();
        return true;
    }

    // ==================== LEVEL STARS & PROGRESS ====================
    public static string StarKey(int levelIndex) => $"LevelStars_{levelIndex}";

    public static int GetLevelStars(int levelIndex)
    {
        int stars = PlayerPrefs.GetInt(StarKey(levelIndex), 0);
        if (stars > 0) return Mathf.Clamp(stars, 1, 3);
        // Legacy migration: cleared levels before star system default to 3 stars
        int maxUnlocked = PlayerPrefs.GetInt(KeyMaxUnlocked, 0);
        if (levelIndex < maxUnlocked) return 3;
        return 0;
    }

    public static void SetLevelStars(int levelIndex, int stars)
    {
        stars = Mathf.Clamp(stars, 1, 3);
        int prev = GetLevelStars(levelIndex);
        if (stars > prev)
        {
            PlayerPrefs.SetInt(StarKey(levelIndex), stars);
            PlayerPrefs.Save();
        }
    }

    public static int GetTotalStars(int maxLevels = TotalGameLevels)
    {
        int total = 0;
        for (int i = 0; i < maxLevels; i++)
            total += GetLevelStars(i);
        return total;
    }

    public static int GetChapterStars(int chapterIndex)
    {
        int start = chapterIndex * 10;
        int total = 0;
        for (int i = start; i < start + 10; i++)
            total += GetLevelStars(i);
        return total;
    }

    public static int GetChapterCompletedCount(int chapterIndex)
    {
        int start = chapterIndex * 10;
        int maxUnlocked = PlayerPrefs.GetInt(KeyMaxUnlocked, 0);
        int count = 0;
        for (int i = start; i < start + 10; i++)
        {
            if (i < maxUnlocked) count++;
        }
        return count;
    }

    public static int GetCompletedLevelsCount()
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(KeyMaxUnlocked, 0), 0, TotalGameLevels);
    }

    // ==================== STAR CHESTS ====================
    public static int GetChestsOpenedCount() => PlayerPrefs.GetInt(KeyStarChestsOpened, 0);

    public static int GetAvailableStarChests()
    {
        int earnedChests = GetTotalStars() / StarsPerChest;
        int opened = GetChestsOpenedCount();
        return Mathf.Max(0, earnedChests - opened);
    }

    public static int ClaimNextStarChest()
    {
        if (GetAvailableStarChests() <= 0) return 0;
        PlayerPrefs.SetInt(KeyStarChestsOpened, GetChestsOpenedCount() + 1);
        AddCoins(ChestCoinReward);
        return ChestCoinReward;
    }

    // ==================== VOCABULARY NOTEBOOK ====================
    public static void RecordVocabWords(IEnumerable<WordData> words)
    {
        if (words == null) return;
        Dictionary<string, string> map = LoadVocabMap();
        bool changed = false;
        foreach (var w in words)
        {
            if (w == null || string.IsNullOrWhiteSpace(w.word)) continue;
            string upper = w.word.Trim().ToUpperInvariant();
            string meaning = string.IsNullOrWhiteSpace(w.meaning) ? "Từ vựng tiếng Anh" : w.meaning.Trim();
            if (!map.ContainsKey(upper))
            {
                map[upper] = meaning;
                changed = true;
            }
        }
        if (changed) SaveVocabMap(map);
    }

    public static List<VocabEntry> GetLearnedVocab()
    {
        Dictionary<string, string> map = LoadVocabMap();
        var list = new List<VocabEntry>(map.Count);
        foreach (var kv in map)
            list.Add(new VocabEntry { word = kv.Key, meaning = kv.Value });
        list.Sort((a, b) => string.Compare(a.word, b.word, StringComparison.Ordinal));
        return list;
    }

    private static Dictionary<string, string> LoadVocabMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string raw = PlayerPrefs.GetString(KeyVocabList, "");
        if (string.IsNullOrEmpty(raw)) return map;
        string[] rows = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string row in rows)
        {
            int sep = row.IndexOf('|');
            if (sep <= 0) continue;
            string word = row.Substring(0, sep).Trim();
            string meaning = row.Substring(sep + 1).Trim();
            if (!string.IsNullOrEmpty(word) && !map.ContainsKey(word))
                map[word] = meaning;
        }
        return map;
    }

    private static void SaveVocabMap(Dictionary<string, string> map)
    {
        var lines = new List<string>(map.Count);
        foreach (var kv in map)
            lines.Add(kv.Key.Replace("|", "") + "|" + kv.Value.Replace("\n", " ").Replace("|", "/"));
        PlayerPrefs.SetString(KeyVocabList, string.Join("\n", lines));
        PlayerPrefs.Save();
    }

    private static HashSet<string> LoadStarredSet()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string raw = PlayerPrefs.GetString(KeyStarredVocab, "");
        if (string.IsNullOrEmpty(raw)) return set;
        foreach (string s in raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = s.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(trimmed)) set.Add(trimmed);
        }
        return set;
    }

    private static void SaveStarredSet(HashSet<string> set)
    {
        var list = new List<string>(set);
        list.Sort(StringComparer.Ordinal);
        PlayerPrefs.SetString(KeyStarredVocab, string.Join(",", list));
        PlayerPrefs.Save();
    }

    public static bool IsVocabStarred(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return false;
        return LoadStarredSet().Contains(word.Trim().ToUpperInvariant());
    }

    public static bool ToggleVocabStarred(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return false;
        string upper = word.Trim().ToUpperInvariant();
        HashSet<string> set = LoadStarredSet();
        bool added;
        if (set.Contains(upper))
        {
            set.Remove(upper);
            added = false;
        }
        else
        {
            set.Add(upper);
            added = true;
        }
        SaveStarredSet(set);
        return added;
    }

    public static int GetStarredVocabCount() => LoadStarredSet().Count;

    public static List<VocabEntry> GetStarredVocabEntries()
    {
        HashSet<string> starred = LoadStarredSet();
        List<VocabEntry> all = GetLearnedVocab();
        var result = new List<VocabEntry>();
        foreach (var entry in all)
        {
            if (starred.Contains(entry.word))
                result.Add(entry);
        }
        return result;
    }

    // ==================== STATS ====================
    public static int GetTotalBonusWords() => PlayerPrefs.GetInt(KeyTotalBonusWords, 0);

    public static void IncrementBonusWord()
    {
        PlayerPrefs.SetInt(KeyTotalBonusWords, GetTotalBonusWords() + 1);
        PlayerPrefs.Save();
    }

    public static int GetBestCombo() => PlayerPrefs.GetInt(KeyBestCombo, 0);

    public static void RecordComboStreak(int combo)
    {
        if (combo > GetBestCombo())
        {
            PlayerPrefs.SetInt(KeyBestCombo, combo);
            PlayerPrefs.Save();
        }
    }

    // ==================== DAILY LOGIN (7 DAYS) ====================
    public static string TodayString() => DateTime.Now.ToString("yyyy-MM-dd");

    public static bool CanClaimDailyLogin()
    {
        return PlayerPrefs.GetString(KeyLoginLastDate, "") != TodayString();
    }

    public static int GetCurrentLoginDayIndex()
    {
        int streak = PlayerPrefs.GetInt(KeyLoginStreak, 0);
        return Mathf.Clamp(streak % 7, 0, 6);
    }

    public static int ClaimDailyLogin()
    {
        if (!CanClaimDailyLogin()) return 0;
        int dayIdx = GetCurrentLoginDayIndex();
        int reward = DailyLoginRewards[dayIdx];
        PlayerPrefs.SetString(KeyLoginLastDate, TodayString());
        PlayerPrefs.SetInt(KeyLoginStreak, PlayerPrefs.GetInt(KeyLoginStreak, 0) + 1);
        AddCoins(reward);
        return reward;
    }

    // ==================== DAILY CHALLENGE ====================
    public static bool IsDailyChallengeCompletedToday()
    {
        return PlayerPrefs.GetString(KeyDailyChallengeDate, "") == TodayString();
    }

    public static int GetDailyChallengeLevelIndex(int totalLevels = TotalGameLevels)
    {
        DateTime today = DateTime.Now.Date;
        int hash = Math.Abs(today.Year * 10000 + today.Month * 100 + today.Day);
        // Pick an engaging non-trivial level (index >= 8)
        if (totalLevels <= 0) return 0;
        int first = Mathf.Min(8, totalLevels - 1);
        return first + (hash % (totalLevels - first));
    }

    public static void MarkDailyChallengeCompleted()
    {
        PlayerPrefs.SetString(KeyDailyChallengeDate, TodayString());
        PlayerPrefs.SetInt(KeyIsDailyRun, 0);
        PlayerPrefs.Save();
    }

    // ==================== ACHIEVEMENTS ====================
    public static bool IsAchievementClaimed(string id) => PlayerPrefs.GetInt("AchClaimed_" + id, 0) == 1;

    public static int GetClaimableAchievementCount()
    {
        int count = 0;
        foreach (var a in Achievements)
        {
            if (!IsAchievementClaimed(a.id) && a.progressGetter() >= a.target)
                count++;
        }
        return count;
    }

    public static int ClaimAchievement(string id)
    {
        foreach (var a in Achievements)
        {
            if (a.id == id && !IsAchievementClaimed(a.id) && a.progressGetter() >= a.target)
            {
                PlayerPrefs.SetInt("AchClaimed_" + id, 1);
                AddCoins(a.rewardCoins);
                return a.rewardCoins;
            }
        }
        return 0;
    }

    // ==================== PLAYER RANK ====================
    public static string GetPlayerRankTitle()
    {
        int stars = GetTotalStars();
        if (stars >= 160) return "Huyền Thoại";
        if (stars >= 110) return "Bậc Thầy Ngôn Từ";
        if (stars >= 70) return "Học Giả";
        if (stars >= 35) return "Nhà Khám Phá";
        if (stars >= 12) return "Người Phiêu Lưu";
        return "Tân Binh";
    }

    public static int GetNextRankStars()
    {
        int stars = GetTotalStars();
        if (stars < 12) return 12;
        if (stars < 35) return 35;
        if (stars < 70) return 70;
        if (stars < 110) return 110;
        if (stars < 160) return 160;
        return 240;
    }

    // ==================== LUCKY WHEEL ====================
    public static readonly int[] WheelRewards = { 15, 25, 40, 100, 20, 35, 60, 50 };

    private static void SyncWheelDate()
    {
        string today = TodayString();
        if (PlayerPrefs.GetString(KeyWheelDate, "") != today)
        {
            PlayerPrefs.SetString(KeyWheelDate, today);
            PlayerPrefs.SetInt(KeyWheelFreeUsed, 0);
            PlayerPrefs.SetInt(KeyWheelAdSpins, 0);
            PlayerPrefs.Save();
        }
    }

    public static bool HasFreeSpinToday()
    {
        SyncWheelDate();
        return PlayerPrefs.GetInt(KeyWheelFreeUsed, 0) == 0;
    }

    public static int RemainingAdSpinsToday()
    {
        SyncWheelDate();
        return Mathf.Max(0, MaxWheelAdSpinsPerDay - PlayerPrefs.GetInt(KeyWheelAdSpins, 0));
    }

    public static bool ClaimWheelSpin(bool free, int reward)
    {
        int coins = GetCoins();
        if (free)
        {
            if (!HasFreeSpinToday()) return false;
            PlayerPrefs.SetInt(KeyWheelFreeUsed, 1);
        }
        else
        {
            if (RemainingAdSpinsToday() <= 0) return false;
            PlayerPrefs.SetInt(KeyWheelAdSpins, PlayerPrefs.GetInt(KeyWheelAdSpins, 0) + 1);
        }

        PlayerPrefs.SetInt(KeyCoins, coins + reward);
        PlayerPrefs.Save();
        return true;
    }

    // ==================== DAILY QUESTS ====================
    public struct DailyQuestInfo
    {
        public string id;
        public string title;
        public int target;
        public int rewardCoins;
    }

    public static readonly DailyQuestInfo[] DailyQuests =
    {
        new DailyQuestInfo { id = "dq_clear_3", title = "Vượt 3 màn chơi trong ngày", target = 3, rewardCoins = 30 },
        new DailyQuestInfo { id = "dq_bonus_5", title = "Tìm 5 từ ẩn mở rộng", target = 5, rewardCoins = 25 },
        new DailyQuestInfo { id = "dq_combo_3", title = "Đạt chuỗi Combo x3 trở lên", target = 3, rewardCoins = 25 }
    };

    private static void SyncDailyQuestsDate()
    {
        string today = TodayString();
        if (PlayerPrefs.GetString("DailyQuestDate", "") != today)
        {
            PlayerPrefs.SetString("DailyQuestDate", today);
            foreach (var q in DailyQuests)
            {
                PlayerPrefs.SetInt("DQ_Prog_" + q.id, 0);
                PlayerPrefs.SetInt("DQ_Claim_" + q.id, 0);
            }
            PlayerPrefs.Save();
        }
    }

    public static void RecordDailyLevelCleared()
    {
        SyncDailyQuestsDate();
        string k = "DQ_Prog_dq_clear_3";
        PlayerPrefs.SetInt(k, PlayerPrefs.GetInt(k, 0) + 1);
        PlayerPrefs.Save();
    }

    public static void RecordDailyBonusWord()
    {
        SyncDailyQuestsDate();
        string k = "DQ_Prog_dq_bonus_5";
        PlayerPrefs.SetInt(k, PlayerPrefs.GetInt(k, 0) + 1);
        PlayerPrefs.Save();
    }

    public static void RecordDailyCombo(int combo)
    {
        SyncDailyQuestsDate();
        string k = "DQ_Prog_dq_combo_3";
        if (combo > PlayerPrefs.GetInt(k, 0))
        {
            PlayerPrefs.SetInt(k, combo);
            PlayerPrefs.Save();
        }
    }

    public static int GetDailyQuestProgress(int index)
    {
        SyncDailyQuestsDate();
        if (index < 0 || index >= DailyQuests.Length) return 0;
        return PlayerPrefs.GetInt("DQ_Prog_" + DailyQuests[index].id, 0);
    }

    public static bool IsDailyQuestClaimed(int index)
    {
        SyncDailyQuestsDate();
        if (index < 0 || index >= DailyQuests.Length) return false;
        return PlayerPrefs.GetInt("DQ_Claim_" + DailyQuests[index].id, 0) == 1;
    }

    public static int ClaimDailyQuest(int index)
    {
        SyncDailyQuestsDate();
        if (index < 0 || index >= DailyQuests.Length) return 0;
        var q = DailyQuests[index];
        if (!IsDailyQuestClaimed(index) && GetDailyQuestProgress(index) >= q.target)
        {
            PlayerPrefs.SetInt("DQ_Claim_" + q.id, 1);
            AddCoins(q.rewardCoins);
            return q.rewardCoins;
        }
        return 0;
    }

    public static int GetClaimableDailyQuestCount()
    {
        SyncDailyQuestsDate();
        int cnt = 0;
        for (int i = 0; i < DailyQuests.Length; i++)
        {
            if (!IsDailyQuestClaimed(i) && GetDailyQuestProgress(i) >= DailyQuests[i].target)
                cnt++;
        }
        return cnt;
    }

    // ==================== CHAPTER BOSS CHESTS ====================
    public static bool IsChapterChestUnlocked(int chapterIndex) => GetChapterCompletedCount(chapterIndex) >= 10;

    public static bool IsChapterChestClaimed(int chapterIndex) => PlayerPrefs.GetInt($"ChapterChestClaimed_{chapterIndex}", 0) == 1;

    public static int ClaimChapterChest(int chapterIndex)
    {
        if (!IsChapterChestUnlocked(chapterIndex) || IsChapterChestClaimed(chapterIndex)) return 0;
        PlayerPrefs.SetInt($"ChapterChestClaimed_{chapterIndex}", 1);
        AddCoins(ChapterBossChestCoins);
        return ChapterBossChestCoins;
    }

    // ==================== BOARD & WHEEL THEMES ====================
    public struct ThemeInfo
    {
        public string name;
        public string desc;
        public int price;
        public Color boardTint;
        public Color wheelTint;
        public Color lineStart;
        public Color lineEnd;
    }

    public static readonly ThemeInfo[] Themes =
    {
        new ThemeInfo
        {
            name = "Gỗ Ấm Cổ Điển",
            desc = "Gam gỗ ấm mặc định",
            price = 0,
            boardTint = Color.white,
            wheelTint = Color.white,
            lineStart = new Color(1f, 0.72f, 0.16f, 0.95f),
            lineEnd = new Color(1f, 0.52f, 0.12f, 0.95f)
        },
        new ThemeInfo
        {
            name = "Ngọc Bích Đại Dương",
            desc = "Ánh ngọc bích mát dịu",
            price = 150,
            boardTint = new Color(0.84f, 0.98f, 1f, 1f),
            wheelTint = new Color(0.88f, 0.98f, 0.96f, 1f),
            lineStart = new Color(0.24f, 0.90f, 0.84f, 0.95f),
            lineEnd = new Color(0.18f, 0.66f, 0.94f, 0.95f)
        },
        new ThemeInfo
        {
            name = "Tử Tinh Ngân Hà",
            desc = "Huyền ảo sắc tím sao đêm",
            price = 250,
            boardTint = new Color(0.92f, 0.86f, 1f, 1f),
            wheelTint = new Color(0.94f, 0.90f, 1f, 1f),
            lineStart = new Color(0.76f, 0.54f, 1f, 0.95f),
            lineEnd = new Color(0.46f, 0.68f, 1f, 0.95f)
        },
        new ThemeInfo
        {
            name = "Hoàng Hôn Anh Đào",
            desc = "Hồng phấn dịu dàng mùa hoa",
            price = 350,
            boardTint = new Color(1f, 0.90f, 0.93f, 1f),
            wheelTint = new Color(1f, 0.94f, 0.96f, 1f),
            lineStart = new Color(1f, 0.56f, 0.70f, 0.95f),
            lineEnd = new Color(1f, 0.74f, 0.44f, 0.95f)
        }
    };

    public static int GetEquippedTheme() => Mathf.Clamp(PlayerPrefs.GetInt(KeyEquippedTheme, 0), 0, Themes.Length - 1);

    public static bool IsThemeUnlocked(int idx) => idx == 0 || PlayerPrefs.GetInt($"ThemeUnlocked_{idx}", 0) == 1;

    public static void EquipTheme(int idx)
    {
        if (idx < 0 || idx >= Themes.Length || !IsThemeUnlocked(idx)) return;
        PlayerPrefs.SetInt(KeyEquippedTheme, idx);
        PlayerPrefs.Save();
    }

    public static bool PurchaseTheme(int idx)
    {
        if (idx < 0 || idx >= Themes.Length || IsThemeUnlocked(idx)) return false;
        if (!SpendCoins(Themes[idx].price)) return false;
        PlayerPrefs.SetInt($"ThemeUnlocked_{idx}", 1);
        PlayerPrefs.SetInt(KeyEquippedTheme, idx);
        PlayerPrefs.Save();
        return true;
    }

    // ==================== UNLOCKABLE SWIPE TRAILS ====================
    public struct SwipeTrailInfo
    {
        public string name;
        public string desc;
        public int price;
        public bool overrideRibbonColors;
        public Color startColor;
        public Color endColor;
        public Color moteColor;
        public float moteIntervalPx;
        public bool fallingPetals;
        public bool doubleRipple;
    }

    public static readonly SwipeTrailInfo[] SwipeTrails =
    {
        new SwipeTrailInfo
        {
            name = "Cổ Điển",
            desc = "Hòa quyện theo giao diện bảng chữ",
            price = 0,
            overrideRibbonColors = false,
            startColor = new Color(1f, 0.72f, 0.16f, 0.96f),
            endColor = new Color(1f, 0.48f, 0.14f, 0.96f),
            moteColor = new Color(1f, 0.92f, 0.65f, 0.78f),
            moteIntervalPx = 44f,
            fallingPetals = false,
            doubleRipple = false
        },
        new SwipeTrailInfo
        {
            name = "Sao Băng Ngân Hà",
            desc = "Ánh sao xanh lơ lấp lánh rực rỡ",
            price = 120,
            overrideRibbonColors = true,
            startColor = new Color(0.25f, 0.90f, 1f, 0.98f),
            endColor = new Color(0.42f, 0.40f, 1f, 0.98f),
            moteColor = new Color(0.75f, 0.96f, 1f, 0.92f),
            moteIntervalPx = 28f,
            fallingPetals = false,
            doubleRipple = false
        },
        new SwipeTrailInfo
        {
            name = "Hoa Anh Đào",
            desc = "Dải hồng dịu dàng kèm cánh hoa rơi",
            price = 180,
            overrideRibbonColors = true,
            startColor = new Color(1f, 0.55f, 0.70f, 0.98f),
            endColor = new Color(1f, 0.89f, 0.93f, 0.98f),
            moteColor = new Color(1f, 0.76f, 0.86f, 0.92f),
            moteIntervalPx = 30f,
            fallingPetals = true,
            doubleRipple = false
        },
        new SwipeTrailInfo
        {
            name = "Lửa Phượng Hoàng",
            desc = "Vệt lửa vàng đỏ + sóng chạm kép",
            price = 260,
            overrideRibbonColors = true,
            startColor = new Color(1f, 0.77f, 0.18f, 0.98f),
            endColor = new Color(1f, 0.27f, 0.21f, 0.98f),
            moteColor = new Color(1f, 0.70f, 0.25f, 0.94f),
            moteIntervalPx = 26f,
            fallingPetals = false,
            doubleRipple = true
        }
    };

    public static int GetEquippedTrail() => Mathf.Clamp(PlayerPrefs.GetInt(KeyEquippedTrail, 0), 0, SwipeTrails.Length - 1);

    public static bool IsTrailUnlocked(int idx) => idx == 0 || PlayerPrefs.GetInt($"TrailUnlocked_{idx}", 0) == 1;

    public static void EquipTrail(int idx)
    {
        if (idx < 0 || idx >= SwipeTrails.Length || !IsTrailUnlocked(idx)) return;
        PlayerPrefs.SetInt(KeyEquippedTrail, idx);
        PlayerPrefs.Save();
    }

    public static bool PurchaseTrail(int idx)
    {
        if (idx < 0 || idx >= SwipeTrails.Length || IsTrailUnlocked(idx)) return false;
        if (!SpendCoins(SwipeTrails[idx].price)) return false;
        PlayerPrefs.SetInt($"TrailUnlocked_{idx}", 1);
        PlayerPrefs.SetInt(KeyEquippedTrail, idx);
        PlayerPrefs.Save();
        return true;
    }

    // ==================== VOCABULARY QUIZ ====================
    private static void SyncQuizDate()
    {
        string today = TodayString();
        if (PlayerPrefs.GetString(KeyQuizDate, "") != today)
        {
            PlayerPrefs.SetString(KeyQuizDate, today);
            PlayerPrefs.SetInt(KeyQuizRewardsToday, 0);
            PlayerPrefs.Save();
        }
    }

    public static int GetRemainingQuizRewardsToday()
    {
        SyncQuizDate();
        return Mathf.Max(0, MaxDailyQuizRewards - PlayerPrefs.GetInt(KeyQuizRewardsToday, 0));
    }

    public static int ClaimVocabQuizReward()
    {
        SyncQuizDate();
        PlayerPrefs.SetInt(KeyTotalQuizCorrect, GetTotalQuizCorrect() + 1);
        int used = PlayerPrefs.GetInt(KeyQuizRewardsToday, 0);
        if (used >= MaxDailyQuizRewards)
        {
            PlayerPrefs.Save();
            return 0;
        }
        PlayerPrefs.SetInt(KeyQuizRewardsToday, used + 1);
        AddCoins(QuizCoinReward);
        return QuizCoinReward;
    }

    public static int GetTotalQuizCorrect() => PlayerPrefs.GetInt(KeyTotalQuizCorrect, 0);

    // ==================== ENDLESS & TUTORIAL ====================
    public static int GetBestEndlessStreak() => PlayerPrefs.GetInt(KeyBestEndlessStreak, 0);

    public static void RecordEndlessStreak(int streak)
    {
        if (streak > GetBestEndlessStreak())
        {
            PlayerPrefs.SetInt(KeyBestEndlessStreak, streak);
            PlayerPrefs.Save();
        }
    }

    public static bool IsSwipeTutorialCompleted() => PlayerPrefs.GetInt(KeyTutorialDone, 0) == 1;

    public static void MarkSwipeTutorialCompleted()
    {
        PlayerPrefs.SetInt(KeyTutorialDone, 1);
        PlayerPrefs.Save();
    }

    // ==================== FULL RESET ====================
    public static void ResetAll(int totalLevels = TotalGameLevels)
    {
        PlayerPrefs.SetInt(KeyCurrentLevel, 0);
        PlayerPrefs.SetInt(KeyMaxUnlocked, 0);
        PlayerPrefs.SetInt(KeyCoins, 100);
        PlayerPrefs.SetInt(KeyStarChestsOpened, 0);
        PlayerPrefs.SetString(KeyVocabList, "");
        PlayerPrefs.SetInt(KeyTotalBonusWords, 0);
        PlayerPrefs.SetInt(KeyBestCombo, 0);
        PlayerPrefs.SetString(KeyLoginLastDate, "");
        PlayerPrefs.SetInt(KeyLoginStreak, 0);
        PlayerPrefs.SetString(KeyDailyChallengeDate, "");
        PlayerPrefs.DeleteKey(KeyDailyProgressDate);
        PlayerPrefs.SetInt(KeyIsDailyRun, 0);
        PlayerPrefs.SetInt(KeyIsEndlessRun, 0);
        PlayerPrefs.SetInt(KeyBestEndlessStreak, 0);
        PlayerPrefs.SetInt(KeyTutorialDone, 0);
        PlayerPrefs.SetString(KeyWheelDate, "");
        PlayerPrefs.SetInt(KeyWheelFreeUsed, 0);
        PlayerPrefs.SetInt(KeyWheelAdSpins, 0);
        PlayerPrefs.SetInt(KeyEquippedTheme, 0);
        PlayerPrefs.SetInt(KeyEquippedTrail, 0);
        PlayerPrefs.SetString(KeyStarredVocab, "");
        PlayerPrefs.SetString(KeyQuizDate, "");
        PlayerPrefs.SetInt(KeyQuizRewardsToday, 0);
        PlayerPrefs.SetInt(KeyTotalQuizCorrect, 0);
        PlayerPrefs.DeleteKey("DailyQuestDate");
        PlayerPrefs.DeleteKey("BonusJarProgress");
        PlayerPrefs.DeleteKey("BonusJarCount");

        for (int i = 0; i < totalLevels; i++)
        {
            PlayerPrefs.DeleteKey(StarKey(i));
            PlayerPrefs.DeleteKey($"LevelProg_HintCount_{i}");
            PlayerPrefs.DeleteKey($"LevelProg_HintCells_{i}");
            PlayerPrefs.DeleteKey($"LevelProg_Main_{i}");
            PlayerPrefs.DeleteKey($"LevelProg_Bonus_{i}");
        }
        for (int c = 0; c < 10; c++)
            PlayerPrefs.DeleteKey($"ChapterChestClaimed_{c}");
        for (int t = 1; t < Themes.Length; t++)
            PlayerPrefs.DeleteKey($"ThemeUnlocked_{t}");
        for (int t = 1; t < SwipeTrails.Length; t++)
            PlayerPrefs.DeleteKey($"TrailUnlocked_{t}");
        foreach (var q in DailyQuests)
        {
            PlayerPrefs.DeleteKey("DQ_Prog_" + q.id);
            PlayerPrefs.DeleteKey("DQ_Claim_" + q.id);
        }
        foreach (var a in Achievements)
            PlayerPrefs.DeleteKey("AchClaimed_" + a.id);

        PlayerPrefs.Save();
    }
}
