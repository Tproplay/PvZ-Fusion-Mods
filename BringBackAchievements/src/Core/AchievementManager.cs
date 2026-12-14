using System;
using System.Collections.Generic;
using BringBackAchievements.Data;

namespace BringBackAchievements.Systems;

public static class AchievementManager
{
    public static readonly HashSet<string> Achievements = new(StringComparer.OrdinalIgnoreCase);
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        AchievementManifest.EnsureLoaded();
        AchievementSaveData.Load(Achievements);
    }

    public static bool IsUnlocked(string id)
    {
        Initialize();
        return Achievements.Contains(id);
    }

    public static bool ArePrerequisitesMet(string id)
    {
        Initialize();
        if (!AchievementManifest.TryGet(id, out var def))
            return true;

        foreach (string req in def.requires)
        {
            if (string.IsNullOrWhiteSpace(req)) continue;
            if (!Achievements.Contains(req))
                return false;
        }
        return true;
    }

    public static bool IsVisible(string id)
    {
        return IsUnlocked(id) || ArePrerequisitesMet(id);
    }

    public static bool Unlock(string id)
    {
        Initialize();
        if (string.IsNullOrWhiteSpace(id)) return false;
        if (Achievements.Contains(id)) return false;
        if (!ArePrerequisitesMet(id)) return false;

        if (!Achievements.Add(id))
            return false;

        AchievementSaveData.Save(Achievements);

        if (AchievementLocalization.TryGetEntry(id, out string title, out _))
        {
            string msg = $"{AchievementLocalization.GetUnlockedBannerPrefix()}{title}";
            Core.LogInfo(msg);
            UI.AchievementText.ShowAchievementToast(id, title);
        }

        UI.AchievementUIRegistry.RefreshMenuIfOpen();
        return true;
    }

    public static void NotifyBoardStart(LevelType levelType)
    {
        Initialize();
        string levelName = levelType.ToString();
        foreach (var def in AchievementManifest.All)
        {
            var trig = def.trigger;
            if (trig == null || !string.Equals(trig.type, "board_start", StringComparison.OrdinalIgnoreCase))
                continue;

            if (trig.levelTypes.Count > 0 &&
                !trig.levelTypes.Exists(l => string.Equals(l, levelName, StringComparison.OrdinalIgnoreCase)))
                continue;

            Unlock(def.id);
        }
    }

    public static void NotifyPlantCreated(PlantType plantType)
    {
        Initialize();
        string plantName = plantType.ToString();
        foreach (var def in AchievementManifest.All)
        {
            var trig = def.trigger;
            if (trig == null || !string.Equals(trig.type, "plant_created", StringComparison.OrdinalIgnoreCase))
                continue;

            if (trig.plants.Exists(p => string.Equals(p, plantName, StringComparison.OrdinalIgnoreCase)))
                Unlock(def.id);
        }
    }
}
