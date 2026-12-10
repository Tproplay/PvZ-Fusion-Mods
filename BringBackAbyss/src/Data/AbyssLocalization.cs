using System;
using System.IO;
using System.Reflection;
using BringBackAbyss.Systems;
using UnityEngine;

namespace BringBackAbyss.Data;

public static class AbyssLocalization
{
    public static bool IsEnglish { get; set; } = true;

    public static void DetectLanguage(GameObject? mainMenuObj)
    {
        if (mainMenuObj == null) return;
        foreach (var tmp in mainMenuObj.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (string.IsNullOrEmpty(tmp.text)) continue;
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

    public static string T(string en, string zh) => IsEnglish ? en : zh;

    public static void SetAllTexts(Transform? root, string text)
    {
        if (root == null) return;
        foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            tmp.text = text;
        }
    }

    public static (Sprite? Normal, Sprite? Hover) LoadEntranceSprites()
    {
        Texture2D? tex = null;

        if (IsEnglish)
        {
            string? modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string[] candidates =
            {
                modDir != null ? Path.Combine(modDir, "Textures", "深渊入口.png") : "",
                modDir != null ? Path.Combine(modDir, "深渊入口.png") : "",
                @"C:\Users\Tproplay\Desktop\Programming\Pvz Fusion Translation\localization\en\Textures\Menu\深渊入口.png"
            };

            foreach (var path in candidates)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    tex = LoadTextureFromPng(path);
                    if (tex != null) break;
                }
            }
        }

        if (tex == null)
        {
            var bundleSprite = AbyssAssetLoader.LoadSprite("深渊入口");
            if (bundleSprite != null)
                tex = bundleSprite.texture;
        }

        if (tex == null) return (null, null);

        // Slice the 1024x1024 atlas into Normal (right) and Hover (left) 343x543 sprites
        if (tex.width >= 701 && tex.height >= 553)
        {
            var normal = Sprite.Create(tex, new Rect(358f, 10f, 343f, 543f), new Vector2(0.5f, 0.5f));
            var hover = Sprite.Create(tex, new Rect(12f, 10f, 343f, 543f), new Vector2(0.5f, 0.5f));
            return (normal, hover);
        }

        var single = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        return (single, single);
    }

    private static Texture2D? LoadTextureFromPng(string filePath)
    {
        try
        {
            byte[] data = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (ImageConversion.LoadImage(tex, data))
                return tex;
        }
        catch (Exception ex)
        {
            BringBackAbyss.Core.LogWarning($"Failed to load PNG '{filePath}': {ex.Message}");
        }
        return null;
    }

    private static Dictionary<string, string>? _menuTranslations;

    public static void Preload() => GetMenuTranslations();

    private static Dictionary<string, string> GetMenuTranslations()
    {
        if (_menuTranslations != null) return _menuTranslations;

        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("BringBackAbyss.Data.localization_en.json");
            if (stream != null)
            {
                using var reader = new StreamReader(stream);
                string json = reader.ReadToEnd();
                var loaded = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (loaded != null)
                {
                    _menuTranslations = new Dictionary<string, string>(loaded, StringComparer.Ordinal);
                    return _menuTranslations;
                }
            }
        }
        catch (Exception ex)
        {
            BringBackAbyss.Core.LogWarning($"Failed to load embedded localization_en.json: {ex.Message}");
        }

        _menuTranslations = new Dictionary<string, string>(StringComparer.Ordinal);
        return _menuTranslations;
    }

    public static void TranslateMenuTexts(GameObject root)
    {
        if (!IsEnglish || root == null) return;

        var tmps = root.GetComponentsInChildren<TMP_Text>(true);
        if (tmps != null)
        {
            foreach (var tmp in tmps)
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                tmp.text = TranslateText(tmp.text);
            }
        }

        var uiTexts = root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
        if (uiTexts != null)
        {
            foreach (var txt in uiTexts)
            {
                if (txt == null || string.IsNullOrEmpty(txt.text)) continue;
                txt.text = TranslateText(txt.text);
            }
        }
    }

    private static string TranslateText(string text)
    {
        string trimmed = text.Trim();
        if (GetMenuTranslations().TryGetValue(trimmed, out var exact))
            return exact;

        if (trimmed.Contains("全新模式") || trimmed.Contains("深渊挑战已开放"))
            return "Abyss Challenge (Season 1)\n\n" +
                   "Clear 30 escalating floors of zombies, collect and upgrade up to 25 Buffs, " +
                   "and spend Chlorophyll in the Fusion Lab to permanently strengthen your plants!\n\n" +
                   "• Normal / Hard / Extreme difficulties\n" +
                   "• Manage active Buffs & Bag slots\n" +
                   "• Earn Chlorophyll on every floor";

        if (trimmed.StartsWith("升级效果"))
            return "Upgrade Effect:\nLv.1: +10% Stats\nLv.2: +20% Stats\nLv.3: +30% Stats";

        if (trimmed.StartsWith("当前等级"))
            return "Current Lv: 0";

        if (trimmed.StartsWith("当前叶绿素：") || trimmed.StartsWith("当前叶绿素:"))
            return trimmed.Replace("当前叶绿素：", "Current Plant Food: ").Replace("当前叶绿素:", "Current Plant Food: ");

        if (trimmed.StartsWith("当前能量：") || trimmed.StartsWith("当前能量:"))
            return trimmed.Replace("当前能量：", "Energy: ").Replace("当前能量:", "Energy: ");

        if (trimmed.StartsWith("刷新次数"))
            return trimmed.Replace("刷新次数：", "Refreshes: ").Replace("刷新次数:", "Refreshes: ").Replace("刷新次数 ", "Refreshes: ");

        if (trimmed.StartsWith("词条数量"))
            return trimmed.Replace("词条数量：", "Buffs: ").Replace("词条数量:", "Buffs: ");

        if (trimmed.StartsWith("价格：") || trimmed.StartsWith("价格:"))
            return trimmed.Replace("价格：", "Price: ").Replace("价格:", "Price: ").Replace("叶绿素", " Plant Food");

        return text;
    }
}
