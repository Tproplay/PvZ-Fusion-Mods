using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BringBackAbyss.Season2;

public static class AbyssS2AssetLoader
{
    private static AssetBundle? _bundle;
    private static readonly Dictionary<string, GameObject> _prefabCache = new();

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
                string externalPath = Path.Combine(modDir, "abyss_s2_ui.bundle");
                if (File.Exists(externalPath))
                {
                    _bundle = AssetBundle.LoadFromFile(externalPath);
                    if (_bundle != null)
                    {
                        Core.LogInfo($"Loaded S2 AssetBundle from {externalPath}");
                        return true;
                    }
                }
            }

            using var stream = asm.GetManifestResourceStream("BringBackAbyss.Assets.abyss_s2_ui.bundle");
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
                    Core.LogInfo("Loaded S2 AssetBundle from embedded resource.");
                    return true;
                }

                Core.LogError("Embedded abyss_s2_ui.bundle failed to load (AssetBundle.LoadFromMemory returned null).");
                return false;
            }

            Core.LogWarning("abyss_s2_ui.bundle not found!");
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load abyss_s2_ui.bundle: {ex}");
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
            Core.LogWarning($"S2 prefab '{prefabName}' not found in abyss_s2_ui.bundle.");

        return prefab;
    }

    public static string? LoadText(string assetName)
    {
        if (!EnsureLoaded() || _bundle == null) return null;
        var ta = _bundle.LoadAsset(assetName, Il2CppType.Of<TextAsset>())?.TryCast<TextAsset>();
        return ta?.text;
    }

    public static TMP_FontAsset? LoadFont(string assetName)
    {
        if (!EnsureLoaded() || _bundle == null) return null;
        return _bundle.LoadAsset(assetName, Il2CppType.Of<TMP_FontAsset>())?.TryCast<TMP_FontAsset>();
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
