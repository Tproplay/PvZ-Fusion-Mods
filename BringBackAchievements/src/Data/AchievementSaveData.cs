using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BringBackAchievements.Data;

public static class AchievementSaveData
{
    private sealed class SavePayload
    {
        public List<int> Unlocked { get; set; } = new();
    }

    private static string SaveFilePath
    {
        get
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "Low",
                "LanPiaoPiao",
                "PlantsVsZombiesRH");
            if (!Directory.Exists(dir))
                dir = AppContext.BaseDirectory;
            return Path.Combine(dir, "BringBackAchievements.json");
        }
    }

    public static void Load(HashSet<Achievement> target)
    {
        target.Clear();
        try
        {
            string path = SaveFilePath;
            if (!File.Exists(path)) return;

            string json = File.ReadAllText(path);
            var payload = JsonSerializer.Deserialize<SavePayload>(json);
            if (payload?.Unlocked == null) return;

            foreach (int id in payload.Unlocked)
                target.Add((Achievement)id);
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load achievements save: {ex.Message}");
        }
    }

    public static void Save(HashSet<Achievement> unlocked)
    {
        try
        {
            string path = SaveFilePath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var payload = new SavePayload();
            foreach (var ach in unlocked)
                payload.Unlocked.Add((int)ach);

            string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to save achievements: {ex.Message}");
        }
    }
}
