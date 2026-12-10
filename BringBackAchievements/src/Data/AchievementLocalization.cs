using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace BringBackAchievements.Data;

public static class AchievementLocalization
{
    private sealed class AchievementJsonEntry
    {
        public int achievement { get; set; }
        public string Name { get; set; } = "";
        public string Text { get; set; } = "";
    }

    private static readonly Dictionary<Achievement, (string Desc, string Title)> _enEntries = new();
    private static readonly Dictionary<Achievement, (string Desc, string Title)> _zhEntries = new();
    private static bool _loaded;

    public static bool IsEnglish { get; set; } = true;

    public static void DetectLanguage(UnityEngine.GameObject? mainMenuObj)
    {
        if (mainMenuObj == null) return;

        // Check core menu buttons specifically first; they are translated in English builds
        string[] probeNames = { "Options", "Help", "Almanac", "Advanture", "Games", "Survival" };
        foreach (string probe in probeNames)
        {
            var tf = UI.AchievementUIRegistry.FindDeep(mainMenuObj.transform, probe);
            if (tf == null) continue;
            foreach (var tmp in tf.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null || string.IsNullOrWhiteSpace(tmp.text)) continue;
                foreach (char c in tmp.text)
                {
                    if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                    {
                        IsEnglish = true;
                        return;
                    }
                    if (c >= 0x4E00 && c <= 0x9FFF)
                    {
                        IsEnglish = false;
                        return;
                    }
                }
            }
        }
    }

    public static void Preload()
    {
        if (_loaded) return;
        _loaded = true;
        LoadEmbedded("BringBackAchievements.Data.AchievementsText_en.json", _enEntries);
        LoadEmbedded("BringBackAchievements.Data.AchievementsText_zh.json", _zhEntries);
    }

    private static void LoadEmbedded(string resourceName, Dictionary<Achievement, (string Desc, string Title)> target)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                Core.LogWarning($"Embedded resource not found: {resourceName}");
                return;
            }
            using var reader = new StreamReader(stream);
            string json = reader.ReadToEnd();
            var parsed = JsonSerializer.Deserialize<Dictionary<string, AchievementJsonEntry>>(json);
            if (parsed == null) return;

            foreach (var kv in parsed)
            {
                var ach = (Achievement)kv.Value.achievement;
                target[ach] = (kv.Value.Name ?? "", kv.Value.Text ?? "");
            }
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load {resourceName}: {ex.Message}");
        }
    }

    public static bool TryGetEntry(Achievement achievement, out string title, out string description)
    {
        Preload();
        var dict = IsEnglish ? _enEntries : _zhEntries;
        if (dict.TryGetValue(achievement, out var entry))
        {
            title = entry.Title;
            description = entry.Desc;
            return true;
        }
        if (_enEntries.TryGetValue(achievement, out var fallback))
        {
            title = fallback.Title;
            description = fallback.Desc;
            return true;
        }
        title = achievement.ToString();
        description = "";
        return false;
    }

    public static string GetUnlockedBannerPrefix()
    {
        return IsEnglish ? "Achievement Unlocked: " : "解锁成就：";
    }
}
