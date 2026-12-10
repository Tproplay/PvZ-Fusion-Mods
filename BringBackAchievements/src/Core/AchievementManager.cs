using System.Collections.Generic;
using BringBackAchievements.Data;

namespace BringBackAchievements.Systems;

public static class AchievementManager
{
    public static readonly HashSet<Achievement> Achievements = new();
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        AchievementLocalization.Preload();
        AchievementSaveData.Load(Achievements);
    }

    public static bool CheckAchievement(Achievement index)
    {
        Initialize();
        return Achievements.Contains(index);
    }

    public static void UnlockAchievement(Achievement index)
    {
        Initialize();
        if (!Achievements.Add(index))
            return;

        AchievementSaveData.Save(Achievements);

        if (AchievementLocalization.TryGetEntry(index, out string title, out _))
        {
            string msg = $"{AchievementLocalization.GetUnlockedBannerPrefix()}{title}";
            Core.LogInfo(msg);
            UI.AchievementText.ShowToast(msg);
        }
    }
}
