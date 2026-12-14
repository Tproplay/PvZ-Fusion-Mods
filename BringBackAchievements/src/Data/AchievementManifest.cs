using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace BringBackAchievements.Data;

public sealed class AchievementTriggerDef
{
    public string type { get; set; } = "";
    public List<string> plants { get; set; } = new();
    public List<string> levelTypes { get; set; } = new();
}

public sealed class AchievementDef
{
    public string id { get; set; } = "";
    public string category { get; set; } = "Adventure";
    public int difficulty { get; set; } = 1;
    public List<string> requires { get; set; } = new();
    public AchievementTriggerDef? trigger { get; set; }
}

public sealed class AchievementManifestPayload
{
    public List<string> categories { get; set; } = new();
    public List<AchievementDef> achievements { get; set; } = new();
}

public static class AchievementManifest
{
    private static readonly Dictionary<string, AchievementDef> _byId = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<AchievementDef> _all = new();
    private static readonly List<string> _categories = new();
    private static bool _loaded;

    public static IReadOnlyList<string> Categories
    {
        get
        {
            EnsureLoaded();
            return _categories;
        }
    }

    public static IReadOnlyList<AchievementDef> All
    {
        get
        {
            EnsureLoaded();
            return _all;
        }
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        string? json = TryReadExternalJson() ?? TryReadEmbeddedJson();
        if (string.IsNullOrWhiteSpace(json))
        {
            Core.LogError("Could not load achievements.json from disk or embedded resource.");
            return;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<AchievementManifestPayload>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (payload == null) return;

            _categories.Clear();
            _categories.AddRange(payload.categories);

            _all.Clear();
            _byId.Clear();
            foreach (var def in payload.achievements)
            {
                if (string.IsNullOrWhiteSpace(def.id)) continue;
                _all.Add(def);
                _byId[def.id] = def;
            }

            Core.LogInfo($"Loaded {_all.Count} custom achievements across {_categories.Count} categories.");
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to parse achievements.json: {ex.Message}");
        }
    }

    public static bool TryGet(string id, out AchievementDef def)
    {
        EnsureLoaded();
        return _byId.TryGetValue(id, out def!);
    }

    public static UnityEngine.Color GetDifficultyColor(int difficulty)
    {
        return difficulty switch
        {
            2 => new UnityEngine.Color(0x2E / 255f, 0xCC / 255f, 0x71 / 255f, 1f), // #2ECC71 Easy
            3 => new UnityEngine.Color(0x34 / 255f, 0x98 / 255f, 0xDB / 255f, 1f), // #3498DB Medium
            4 => new UnityEngine.Color(0x9B / 255f, 0x59 / 255f, 0xB6 / 255f, 1f), // #9B59B6 Hard
            5 => new UnityEngine.Color(0xE7 / 255f, 0x4C / 255f, 0x3C / 255f, 1f), // #E74C3C Extreme
            _ => UnityEngine.Color.white                                            // #FFFFFF Basic
        };
    }

    public static UnityEngine.Color GetDifficultyColor(string id)
    {
        return TryGet(id, out var def) ? GetDifficultyColor(def.difficulty) : UnityEngine.Color.white;
    }

    private static string? TryReadExternalJson()
    {
        try
        {
            string? modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(modDir)) return null;
            string externalPath = Path.Combine(modDir, "achievements.json");
            if (File.Exists(externalPath))
            {
                Core.LogInfo($"Loading external manifest: {externalPath}");
                return File.ReadAllText(externalPath);
            }
        }
        catch { }
        return null;
    }

    private static string? TryReadEmbeddedJson()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("BringBackAchievements.Data.achievements.json");
            if (stream == null) return null;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch { }
        return null;
    }
}
