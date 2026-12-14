using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace BringBackAchievements.Data;

public static class AchievementLocalization
{
    private sealed class LocaleAchEntry
    {
        public string title { get; set; } = "";
        public string description { get; set; } = "";
    }

    private sealed class LocaleUiSection
    {
        public string windowTitle { get; set; } = "Achievements";
        public string back { get; set; } = "Back";
        public string toastHeader { get; set; } = "Achievement Made:";
        public string unlockedBanner { get; set; } = "Achievement Made: ";
        public string lockedTitle { get; set; } = "???";
        public string lockedDescription { get; set; } = "Unlock the previous achievement first.";
        public Dictionary<string, string> categories { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class LocalePayload
    {
        public LocaleUiSection ui { get; set; } = new();
        public Dictionary<string, LocaleAchEntry> achievements { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private static readonly Dictionary<string, LocalePayload> _locales = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loaded;

    public static string CurrentLanguage { get; set; } = "en";

    public static bool IsEnglish
    {
        get => string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        set => CurrentLanguage = value ? "en" : "zh";
    }

    public static void DetectLanguage(GameObject? mainMenuObj)
    {
        if (mainMenuObj == null) return;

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
                        CurrentLanguage = "en";
                        return;
                    }
                    if (c >= 0x4E00 && c <= 0x9FFF)
                    {
                        CurrentLanguage = "zh";
                        return;
                    }
                }
            }
        }
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        LoadEmbedded("en", "BringBackAchievements.Data.locales.en.json");
        LoadExternalLocales();
    }

    private static LocalePayload GetActivePayload()
    {
        EnsureLoaded();
        if (_locales.TryGetValue(CurrentLanguage, out var active))
            return active;
        if (_locales.TryGetValue("en", out var en))
            return en;
        return new LocalePayload();
    }

    private static void LoadEmbedded(string langCode, string resourceName)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream(resourceName);
            if (stream == null) return;
            using var reader = new StreamReader(stream);
            ParseAndStore(langCode, reader.ReadToEnd());
        }
        catch (Exception ex)
        {
            Core.LogWarning($"Failed to load embedded locale '{langCode}': {ex.Message}");
        }
    }

    private static void LoadExternalLocales()
    {
        try
        {
            string? modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(modDir)) return;
            string localesDir = Path.Combine(modDir, "locales");
            if (!Directory.Exists(localesDir)) return;

            foreach (string file in Directory.GetFiles(localesDir, "*.json"))
            {
                string langCode = Path.GetFileNameWithoutExtension(file);
                ParseAndStore(langCode, File.ReadAllText(file));
                Core.LogInfo($"Loaded external locale: {langCode} ({file})");
            }
        }
        catch (Exception ex)
        {
            Core.LogWarning($"Failed to scan external locales folder: {ex.Message}");
        }
    }

    private static void ParseAndStore(string langCode, string json)
    {
        var payload = JsonSerializer.Deserialize<LocalePayload>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        if (payload != null)
            _locales[langCode] = payload;
    }

    public static bool TryGetEntry(string id, out string title, out string description)
    {
        var active = GetActivePayload();
        if (active.achievements.TryGetValue(id, out var entry))
        {
            title = entry.title;
            description = entry.description;
            return true;
        }
        if (_locales.TryGetValue("en", out var fallback) && fallback.achievements.TryGetValue(id, out var fb))
        {
            title = fb.title;
            description = fb.description;
            return true;
        }
        title = id;
        description = "";
        return false;
    }

    public static string GetWindowTitle() => GetActivePayload().ui.windowTitle;
    public static string GetBackLabel() => GetActivePayload().ui.back;
    public static string GetLockedTitle() => GetActivePayload().ui.lockedTitle;
    public static string GetLockedDescription() => GetActivePayload().ui.lockedDescription;
    public static string GetToastHeader() => GetActivePayload().ui.toastHeader;
    public static string GetUnlockedBannerPrefix() => GetActivePayload().ui.unlockedBanner;

    public static string GetCategoryLabel(string category)
    {
        var cats = GetActivePayload().ui.categories;
        if (cats != null && cats.TryGetValue(category, out var label) && !string.IsNullOrEmpty(label))
            return label;
        return category;
    }
}
