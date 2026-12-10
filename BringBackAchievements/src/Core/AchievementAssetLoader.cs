using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BringBackAchievements.Systems;

public static class AchievementAssetLoader
{
    private static AssetBundle? _bundle;
    private static readonly Dictionary<string, GameObject> _prefabCache = new();
    private static readonly Dictionary<string, Sprite> _spriteCache = new();

    public static bool EnsureLoaded()
    {
        if (_bundle != null) return true;

        try
        {
            var asm = Assembly.GetExecutingAssembly();
            string? modDir = Path.GetDirectoryName(asm.Location);
            if (!string.IsNullOrEmpty(modDir))
            {
                string externalPath = Path.Combine(modDir, "achievement_ui.bundle");
                if (File.Exists(externalPath))
                {
                    _bundle = AssetBundle.LoadFromFile(externalPath);
                    if (_bundle != null)
                    {
                        Core.LogInfo($"Loaded AssetBundle from {externalPath}");
                        return true;
                    }
                }
            }

            using var stream = asm.GetManifestResourceStream("BringBackAchievements.Assets.achievement_ui.bundle");
            if (stream != null)
            {
                byte[] bytes = new byte[stream.Length];
                int read = 0;
                while (read < bytes.Length)
                {
                    int n = stream.Read(bytes, read, bytes.Length - read);
                    if (n == 0) break;
                    read += n;
                }
                _bundle = AssetBundle.LoadFromMemory(bytes);
                if (_bundle != null)
                {
                    Core.LogInfo("Loaded AssetBundle from embedded resource.");
                    return true;
                }
            }

            Core.LogWarning("achievement_ui.bundle not found!");
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load achievement_ui.bundle: {ex}");
        }

        return false;
    }

    public static GameObject? LoadPrefab(string prefabName)
    {
        if (_prefabCache.TryGetValue(prefabName, out var cached) && cached != null)
            return cached;

        if (!EnsureLoaded() || _bundle == null) return null;

        var logger = Debug.unityLogger.TryCast<UnityEngine.Logger>();
        bool prevLog = logger?.logEnabled ?? true;
        if (logger != null) logger.logEnabled = false;
        try
        {
            var prefab = _bundle.LoadAsset(prefabName, Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
            if (prefab != null)
                _prefabCache[prefabName] = prefab;
            else
                Core.LogWarning($"Prefab '{prefabName}' not found in achievement_ui.bundle.");

            return prefab;
        }
        finally
        {
            if (logger != null) logger.logEnabled = prevLog;
        }
    }

    public static Sprite? LoadSprite(string spriteName)
    {
        if (_spriteCache.TryGetValue(spriteName, out var cached) && cached != null)
            return cached;

        if (!EnsureLoaded() || _bundle == null) return null;

        var sprite = _bundle.LoadAsset(spriteName, Il2CppType.Of<Sprite>())?.TryCast<Sprite>();
        if (sprite != null)
            _spriteCache[spriteName] = sprite;

        return sprite;
    }

    public static Sprite? LoadEmbeddedPngSprite(string resourceName)
    {
        if (_spriteCache.TryGetValue(resourceName, out var cached) && cached != null)
            return cached;

        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream(resourceName);
            if (stream == null) return null;

            byte[] bytes = new byte[stream.Length];
            int read = 0;
            while (read < bytes.Length)
            {
                int n = stream.Read(bytes, read, bytes.Length - read);
                if (n == 0) break;
                read += n;
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, bytes, false))
                return null;

            tex.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[resourceName] = sprite;
            return sprite;
        }
        catch (Exception ex)
        {
            Core.LogWarning($"LoadEmbeddedPngSprite({resourceName}) failed: {ex.Message}");
            return null;
        }
    }
}
