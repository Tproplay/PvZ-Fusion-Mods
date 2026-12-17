using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BringBackAbyss.Data;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BringBackAbyss.Systems;

public static class AbyssAssetLoader
{
    private static AssetBundle? _bundle;
    private static readonly Dictionary<string, GameObject> _prefabCache = new();
    private static readonly Dictionary<AbyssBuff, Sprite> _iconCache = new();

    public static bool EnsureLoaded()
    {
        if (_bundle != null) return true;

        try
        {
            var asm = Assembly.GetExecutingAssembly();
            string? modDir = Path.GetDirectoryName(asm.Location);
#if BEPINEX
            if (string.IsNullOrEmpty(modDir))
                modDir = BepInEx.Paths.PluginPath;
#endif
            if (!string.IsNullOrEmpty(modDir))
            {
                string externalPath = Path.Combine(modDir, "abyss_ui.bundle");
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

            using var stream = asm.GetManifestResourceStream("BringBackAbyss.Assets.abyss_ui.bundle");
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

                Core.LogError("Embedded abyss_ui.bundle failed to load (AssetBundle.LoadFromMemory returned null).");
                return false;
            }

            Core.LogWarning("abyss_ui.bundle not found! Place abyss_ui.bundle next to BringBackAbyss.dll.");
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load abyss_ui.bundle: {ex}");
        }

        return false;
    }

    public static GameObject? LoadPrefab(string prefabName)
    {
        if (_prefabCache.TryGetValue(prefabName, out var cached) && cached != null)
            return cached;

        if (!EnsureLoaded() || _bundle == null) return null;

        var prefab = _bundle.LoadAsset(prefabName, Il2CppType.Of<GameObject>())?.TryCast<GameObject>();
        if (prefab != null)
            _prefabCache[prefabName] = prefab;
        else
            Core.LogWarning($"Prefab '{prefabName}' not found in abyss_ui.bundle.");

        return prefab;
    }

    public static Sprite? LoadBuffSprite(AbyssBuff buff)
    {
        if (_iconCache.TryGetValue(buff, out var cached) && cached != null)
            return cached;

        var sprite = LoadSprite(buff.ToString());
        if (sprite != null)
            _iconCache[buff] = sprite;

        return sprite;
    }

    public static Sprite? LoadSprite(string spriteName)
    {
        if (!EnsureLoaded() || _bundle == null) return null;

        var sprite = _bundle.LoadAsset(spriteName, Il2CppType.Of<Sprite>())?.TryCast<Sprite>();
        if (sprite != null) return sprite;

        var tex = _bundle.LoadAsset(spriteName, Il2CppType.Of<Texture2D>())?.TryCast<Texture2D>();
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

        return null;
    }

    public static GameObject? InstantiateUI(string prefabName, Transform? parent = null)
    {
        var prefab = LoadPrefab(prefabName);
        if (prefab == null) return null;
        return parent != null
            ? UnityEngine.Object.Instantiate(prefab, parent)
            : UnityEngine.Object.Instantiate(prefab);
    }
}
