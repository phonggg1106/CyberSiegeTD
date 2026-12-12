using UnityEngine;

namespace AnutoTD.Core
{
    public static class SaveSystem
    {
        public const int MaxStage = 50;
        public const bool UnlockAllStagesForTesting = true;

        private const string UnlockedStageKey = "AnutoTD.Progress.v1.UnlockedStage";
        private const string BestStarsKeyPrefix = "AnutoTD.Progress.v1.Stars.";

        public static int HighestUnlockedStage =>
            Mathf.Clamp(PlayerPrefs.GetInt(UnlockedStageKey, 1), 1, MaxStage);

        public static bool IsStageUnlocked(int stageIndex)
        {
            return stageIndex >= 1 && stageIndex <= MaxStage &&
                (UnlockAllStagesForTesting || stageIndex <= HighestUnlockedStage);
        }

        public static int GetBestStars(int stageIndex)
        {
            if (stageIndex < 1 || stageIndex > MaxStage) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt(BestStarsKeyPrefix + stageIndex, 0), 0, 3);
        }

        public static void RecordWin(int stageIndex, int earnedStars)
        {
            if (stageIndex < 1 || stageIndex > MaxStage) return;

            int stars = Mathf.Clamp(earnedStars, 1, 3);
            bool changed = false;

            if (stars > GetBestStars(stageIndex))
            {
                PlayerPrefs.SetInt(BestStarsKeyPrefix + stageIndex, stars);
                changed = true;
            }

            int nextUnlocked = Mathf.Min(stageIndex + 1, MaxStage);
            if (nextUnlocked > HighestUnlockedStage)
            {
                PlayerPrefs.SetInt(UnlockedStageKey, nextUnlocked);
                changed = true;
            }

            if (changed) PlayerPrefs.Save();
        }
    }
}
