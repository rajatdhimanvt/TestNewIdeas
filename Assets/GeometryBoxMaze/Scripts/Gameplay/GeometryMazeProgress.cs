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
        private const string PREF_LAST_SPIN_DATE = "GeometryMaze_LastFreeSpinDate";
        private const string PREF_GIFT_PREFIX = "GeometryMaze_MilestoneGift_";

        public static event Action OnProgressChanged;

        public static int Coins
        {
            get
            {
                if (PlayerDataManager.HasInstance)
                {
                    return PlayerDataManager.Instance.Coins;
                }
                return Mathf.Max(0, PlayerPrefs.GetInt(PREF_COINS, 100));
            }
        }

        public static int Shields => Mathf.Max(0, PlayerPrefs.GetInt(PREF_SHIELDS, 1));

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

        public static bool CanClaimMilestoneGift(int afterLevelNumber, int unlockedCount)
        {
            return !IsMilestoneGiftClaimed(afterLevelNumber) && unlockedCount > afterLevelNumber;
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

        public static int GetTotalStarsEarned(GeometryMazeLevelCatalog catalog)
        {
            if (catalog == null) return 0;
            int total = 0;
            for (int i = 0; i < catalog.LevelCount; i++)
            {
                GeometryMazeLevelData lvl = catalog.GetLevelByIndex(i);
                if (lvl != null) total += GetSavedStars(lvl.levelNumber);
            }
            return total;
        }

        public static int SaveLevelCompletion(int levelIndex, int totalLevels, int levelNumber, int stars, float timeTaken)
        {
            int prevStars = GetSavedStars(levelNumber);
            if (stars > prevStars)
            {
                PlayerPrefs.SetInt($"{PREF_STARS_PREFIX}{levelNumber}", stars);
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
    }
}
