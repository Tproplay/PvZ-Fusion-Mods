using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BringBackAchievements.Data;

public static class AchievementSaveData
{
    private sealed class SavePayload
    {
        public List<string> Unlocked { get; set; } = new();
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
            return Path.Combine(dir, "CustomAchievements.json");
        }
    }

    public static void Load(HashSet<string> target)
    {
        target.Clear();
        try
        {
            string path = SaveFilePath;
            if (!File.Exists(path)) return;

            string json = File.ReadAllText(path);
            var payload = JsonSerializer.Deserialize<SavePayload>(json);
            if (payload?.Unlocked == null) return;

            foreach (string id in payload.Unlocked)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    target.Add(id);
            }
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load custom achievements save: {ex.Message}");
        }
    }

    public static void Save(HashSet<string> unlocked)
    {
        try
        {
            string path = SaveFilePath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var payload = new SavePayload();
            foreach (string id in unlocked)
                payload.Unlocked.Add(id);

            string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to save custom achievements: {ex.Message}");
        }
    }
}
