using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Persistent player progress, star ratings, best times, coins, Pit-Hole Shields,
    /// daily free spin timer, and Zigzag milestone gifts for Geometry Box Maze.
    /// Syncs coins with PlayerDataManager when present in the active session.
    /// </summary>
    public static class GeometryMazeProgress
    {
        private const string PREF_UNLOCKED_COUNT = "GeometryMaze_UnlockedCount";
        private const string PREF_STARS_PREFIX = "GeometryMaze_Stars_L";
        private const string PREF_BESTTIME_PREFIX = "GeometryMaze_BestTime_L";
        private const string PREF_COINS = "GeometryMaze_Coins";
        private const string PREF_SHIELDS = "GeometryMaze_Shields";
        private const string PREF_PATH_GUIDES = "GeometryMaze_PathGuides";
        private const string PREF_LAST_SPIN_DATE = "GeometryMaze_LastFreeSpinDate";
        private const string PREF_GIFT_PREFIX = "GeometryMaze_MilestoneGift_";
        private const string PREF_DAILY_DONE_DATE = "GeometryMaze_DailyDoneDate";
        private const string PREF_DAILY_BEST_SEC = "GeometryMaze_DailyBestSec_";
        private const string PREF_DAILY_STREAK = "GeometryMaze_DailyStreak";
        private const string PREF_ENDLESS_BEST = "GeometryMaze_BestEndlessStreak";
        private const string PREF_CLEAN_CROWN_PREFIX = "GeometryMaze_CleanCrown_L";
        private const string PREF_ALL_PINS_PREFIX = "GeometryMaze_AllPinsBadge_L";
        private const string PREF_PRACTICE_DONE = "GeometryMaze_PracticeLevel0Done_v1";
        private const string PREF_TEST_COINS_GRANTED = "GeometryMaze_TestCoinsGrant_5000_v1";
        public const int COINS_PER_PIN = 10;
        public const int ALL_PINS_BONUS_COINS = 25;

        public static event Action OnProgressChanged;

        public static int Coins
        {
            get
            {
                if (PlayerDataManager.HasInstance)
                {
                    return PlayerDataManager.Instance.Coins;
                }
                return Mathf.Max(0, PlayerPrefs.GetInt(PREF_COINS, 5000));
            }
        }

        public static void EnsureStarterCoinsGranted()
        {
            if (PlayerPrefs.GetInt(PREF_TEST_COINS_GRANTED, 0) == 1) return;
            PlayerPrefs.SetInt(PREF_TEST_COINS_GRANTED, 1);
            int cur = Coins;
            if (cur < 5000)
            {
                AddCoins(5000 - cur);
            }
            PlayerPrefs.Save();
        }

        public static int Shields => Mathf.Max(0, PlayerPrefs.GetInt(PREF_SHIELDS, 1));
        public static int PathGuides => Mathf.Max(0, PlayerPrefs.GetInt(PREF_PATH_GUIDES, 2));

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            if (PlayerDataManager.HasInstance)
            {
                PlayerDataManager.Instance.AddCoins(amount);
            }
            else
            {
                PlayerPrefs.SetInt(PREF_COINS, Coins + amount);
                PlayerPrefs.Save();
            }
            OnProgressChanged?.Invoke();
        }

        public static bool SpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Coins < amount) return false;

            if (PlayerDataManager.HasInstance)
            {
                if (!PlayerDataManager.Instance.DeductCoins(amount)) return false;
            }
            else
            {
                PlayerPrefs.SetInt(PREF_COINS, Coins - amount);
                PlayerPrefs.Save();
            }
            OnProgressChanged?.Invoke();
            return true;
        }

        public static void AddShields(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(PREF_SHIELDS, Shields + amount);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        public static bool TryConsumeShield()
        {
            int cur = Shields;
            if (cur <= 0) return false;
            PlayerPrefs.SetInt(PREF_SHIELDS, cur - 1);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return true;
        }

        public static void AddPathGuides(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(PREF_PATH_GUIDES, PathGuides + amount);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        public static bool TryConsumePathGuide()
        {
            int cur = PathGuides;
            if (cur <= 0) return false;
            PlayerPrefs.SetInt(PREF_PATH_GUIDES, cur - 1);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return true;
        }

        public static bool CanFreeSpin()
        {
            string last = PlayerPrefs.GetString(PREF_LAST_SPIN_DATE, string.Empty);
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            return last != today;
        }

        public static void RecordFreeSpin()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            PlayerPrefs.SetString(PREF_LAST_SPIN_DATE, today);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        public static bool IsMilestoneGiftClaimed(int afterLevelNumber)
        {
            return PlayerPrefs.GetInt($"{PREF_GIFT_PREFIX}{afterLevelNumber}", 0) == 1;
        }

        public static bool CanClaimMilestoneGift(int afterLevelNumber, int unlockedCount, int requiredClearedCount = -1)
        {
            if (IsMilestoneGiftClaimed(afterLevelNumber)) return false;
            int threshold = requiredClearedCount > 0 ? requiredClearedCount : afterLevelNumber;
            return unlockedCount > threshold || (afterLevelNumber > 0 && GetSavedStars(afterLevelNumber) > 0);
        }

        public static void ClaimMilestoneGift(int afterLevelNumber, out int bonusCoins, out int bonusShields, int customCoins = 0, int customShields = 1)
        {
            PlayerPrefs.SetInt($"{PREF_GIFT_PREFIX}{afterLevelNumber}", 1);
            bonusCoins = customCoins > 0 ? customCoins : (75 + afterLevelNumber * 5);
            bonusShields = Mathf.Max(1, customShields);
            AddCoins(bonusCoins);
            AddShields(bonusShields);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        public static int GetUnlockedCount(int totalLevels)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(PREF_UNLOCKED_COUNT, 1), 1, Mathf.Max(1, totalLevels));
        }

        public static int GetSavedStars(int levelNumber)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt($"{PREF_STARS_PREFIX}{levelNumber}", 0), 0, 3);
        }

        public static float GetBestTime(int levelNumber)
        {
            return PlayerPrefs.GetFloat($"{PREF_BESTTIME_PREFIX}{levelNumber}", 0f);
        }

        private const string PREF_TOTAL_STARS_CACHE = "GeometryMaze_TotalStarsCache";

        public static int TotalStarsEarnedQuick
        {
            get
            {
                int cached = PlayerPrefs.GetInt(PREF_TOTAL_STARS_CACHE, -1);
                if (cached >= 0) return cached;
                int sum = 0;
                for (int i = 1; i <= 60; i++) sum += GetSavedStars(i);
                PlayerPrefs.SetInt(PREF_TOTAL_STARS_CACHE, sum);
                return sum;
            }
        }

        public static int GetTotalStarsEarned(GeometryMazeLevelCatalog catalog)
        {
            if (catalog == null) return TotalStarsEarnedQuick;
            int total = 0;
            for (int i = 0; i < catalog.LevelCount; i++)
            {
                GeometryMazeLevelData lvl = catalog.GetLevelByIndex(i);
                if (lvl != null) total += GetSavedStars(lvl.levelNumber);
            }
            PlayerPrefs.SetInt(PREF_TOTAL_STARS_CACHE, total);
            return total;
        }

        public static int SaveLevelCompletion(int levelIndex, int totalLevels, int levelNumber, int stars, float timeTaken)
        {
            int prevStars = GetSavedStars(levelNumber);
            if (stars > prevStars)
            {
                PlayerPrefs.SetInt($"{PREF_STARS_PREFIX}{levelNumber}", stars);
                int prevTotal = TotalStarsEarnedQuick;
                PlayerPrefs.SetInt(PREF_TOTAL_STARS_CACHE, Mathf.Max(0, prevTotal + (stars - prevStars)));
            }

            float prevBest = GetBestTime(levelNumber);
            if (prevBest <= 0.01f || timeTaken < prevBest)
            {
                PlayerPrefs.SetFloat($"{PREF_BESTTIME_PREFIX}{levelNumber}", timeTaken);
            }

            if (levelIndex + 2 > GetUnlockedCount(totalLevels))
            {
                PlayerPrefs.SetInt(PREF_UNLOCKED_COUNT, Mathf.Clamp(levelIndex + 2, 1, Mathf.Max(1, totalLevels)));
            }

            int earned = 20 + (levelNumber * 5) + (stars * 10) + (prevStars == 0 ? 15 : 0);
            AddCoins(earned);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return earned;
        }

        public enum DailyMedalRank
        {
            None = 0,
            Bronze = 1,
            Silver = 2,
            Gold = 3
        }

        public static string TodayUtcKey => DateTime.UtcNow.ToString("yyyyMMdd");

        public static int GetDailySeed()
        {
            if (int.TryParse(TodayUtcKey, out int parsed)) return parsed;
            return DateTime.UtcNow.Year * 10000 + DateTime.UtcNow.Month * 100 + DateTime.UtcNow.Day;
        }

        public static bool IsDailyCompletedToday()
        {
            return PlayerPrefs.GetString(PREF_DAILY_DONE_DATE, string.Empty) == TodayUtcKey;
        }

        public static int DailyStreak => Mathf.Max(0, PlayerPrefs.GetInt(PREF_DAILY_STREAK, 0));

        public static float GetTodayDailyBestTime()
        {
            return PlayerPrefs.GetFloat(PREF_DAILY_BEST_SEC + TodayUtcKey, 0f);
        }

        public static void GetDailyTargetTimes(GeometryMazeLevelData dailyLvl, out float goldSec, out float silverSec)
        {
            goldSec = dailyLvl != null && dailyLvl.threeStarTime > 1f ? dailyLvl.threeStarTime : 16f;
            silverSec = Mathf.Max(goldSec + 4f, Mathf.Round(goldSec * 1.45f));
        }

        public static DailyMedalRank GetDailyRankForTime(float timeTaken, float goldSec, float silverSec)
        {
            if (timeTaken <= 0.01f) return DailyMedalRank.None;
            if (timeTaken <= goldSec) return DailyMedalRank.Gold;
            if (timeTaken <= silverSec) return DailyMedalRank.Silver;
            return DailyMedalRank.Bronze;
        }

        public static DailyMedalRank GetTodayDailyBestRank(GeometryMazeLevelData dailyLvl)
        {
            float best = GetTodayDailyBestTime();
            if (best <= 0.01f) return DailyMedalRank.None;
            GetDailyTargetTimes(dailyLvl, out float goldSec, out float silverSec);
            return GetDailyRankForTime(best, goldSec, silverSec);
        }

        public static string GetDailyRankLabel(DailyMedalRank rank)
        {
            switch (rank)
            {
                case DailyMedalRank.Gold: return "GOLD";
                case DailyMedalRank.Silver: return "SILVER";
                case DailyMedalRank.Bronze: return "BRONZE";
                default: return "UNRANKED";
            }
        }

        public static string FormatDailyShareText(GeometryMazeLevelData dailyLvl, float runTimeTaken)
        {
            GetDailyTargetTimes(dailyLvl, out float goldSec, out float silverSec);
            float best = GetTodayDailyBestTime();
            if (best <= 0.01f || (runTimeTaken > 0.01f && runTimeTaken < best)) best = runTimeTaken;
            DailyMedalRank rank = GetDailyRankForTime(best, goldSec, silverSec);
            return $"GEOMETRY BOX MAZE • DAILY CHALLENGE #{GetDailySeed()}\n"
                 + $"Medal Tier: {GetDailyRankLabel(rank)} MEDAL\n"
                 + $"Run: {runTimeTaken:0.0}s | Best Today: {best:0.0}s\n"
                 + $"Cutoffs: Gold <= {goldSec:0}s | Silver <= {silverSec:0}s\n"
                 + $"Daily Streak: {DailyStreak}d";
        }

        private const string PREF_DAILY_BEST_RANK = "GeometryMaze_DailyBestRank_";

        public static DailyMedalRank GetTodayDailySavedRank()
        {
            return (DailyMedalRank)Mathf.Clamp(PlayerPrefs.GetInt(PREF_DAILY_BEST_RANK + TodayUtcKey, 0), 0, 3);
        }

        public static int CompleteDailyChallenge(float timeTaken, float goldSec = 16f, float silverSec = 24f)
        {
            string today = TodayUtcKey;
            string prevDay = PlayerPrefs.GetString(PREF_DAILY_DONE_DATE, string.Empty);
            string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd");

            bool firstToday = prevDay != today;
            if (firstToday)
            {
                int streak = prevDay == yesterday ? (DailyStreak + 1) : 1;
                PlayerPrefs.SetInt(PREF_DAILY_STREAK, streak);
                PlayerPrefs.SetString(PREF_DAILY_DONE_DATE, today);
            }

            float prevBest = GetTodayDailyBestTime();
            if (prevBest <= 0.01f || timeTaken < prevBest)
            {
                PlayerPrefs.SetFloat(PREF_DAILY_BEST_SEC + today, timeTaken);
                DailyMedalRank rank = GetDailyRankForTime(timeTaken, goldSec, silverSec);
                PlayerPrefs.SetInt(PREF_DAILY_BEST_RANK + today, (int)rank);
            }

            int reward = firstToday ? 150 : 30;
            AddCoins(reward);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return reward;
        }

        public static int BestEndlessStreak => Mathf.Max(0, PlayerPrefs.GetInt(PREF_ENDLESS_BEST, 0));

        public static void RecordEndlessStreak(int streak)
        {
            if (streak > BestEndlessStreak)
            {
                PlayerPrefs.SetInt(PREF_ENDLESS_BEST, streak);
                PlayerPrefs.Save();
                OnProgressChanged?.Invoke();
            }
        }

        public static bool HasCleanRunCrown(int levelNumber)
        {
            return levelNumber > 0 && PlayerPrefs.GetInt(PREF_CLEAN_CROWN_PREFIX + levelNumber, 0) == 1;
        }

        public static bool TryAwardCleanRunCrown(int levelNumber, out int bonusCoins)
        {
            bonusCoins = 0;
            if (levelNumber <= 0) return false;
            bool firstTime = !HasCleanRunCrown(levelNumber);
            if (firstTime)
            {
                PlayerPrefs.SetInt(PREF_CLEAN_CROWN_PREFIX + levelNumber, 1);
                bonusCoins = 25;
                AddCoins(bonusCoins);
                PlayerPrefs.Save();
                OnProgressChanged?.Invoke();
            }
            return firstTime;
        }

        public static bool HasAllPinsBadge(int levelNumber)
        {
            return levelNumber > 0 && PlayerPrefs.GetInt(PREF_ALL_PINS_PREFIX + levelNumber, 0) == 1;
        }

        public static bool TryAwardAllPinsBadge(int levelNumber, out int bonusCoins)
        {
            bonusCoins = ALL_PINS_BONUS_COINS;
            if (levelNumber <= 0)
            {
                AddCoins(bonusCoins);
                return true;
            }
            bool firstTime = !HasAllPinsBadge(levelNumber);
            if (firstTime)
            {
                PlayerPrefs.SetInt(PREF_ALL_PINS_PREFIX + levelNumber, 1);
            }
            else
            {
                bonusCoins = 15;
            }
            AddCoins(bonusCoins);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return firstTime;
        }

        public static bool HasCompletedPracticeLevel0()
        {
            return PlayerPrefs.GetInt(PREF_PRACTICE_DONE, 0) == 1;
        }

        public static int CompletePracticeLevel0()
        {
            bool first = !HasCompletedPracticeLevel0();
            if (first)
            {
                PlayerPrefs.SetInt(PREF_PRACTICE_DONE, 1);
            }
            int reward = first ? 50 : 15;
            AddCoins(reward);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return reward;
        }
    }
}
