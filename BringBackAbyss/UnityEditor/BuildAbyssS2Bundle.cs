#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;

public static class BuildAbyssS2Bundle
{
    [MenuItem("BringBackAbyss/Build Abyss S2 AssetBundle (Windows)")]
    public static void Build()
    {
        const string basePath = "Assets/Assets/BringBackAbyss/Resources";
        string[] candidateAssets = new[]
        {
            basePath + "/ui/prefabs/AbyssMenu.prefab",
            basePath + "/ui/prefabs/AbyssBuffMenu.prefab",
            basePath + "/ui/prefabs/AbyssBuffAlmanac.prefab",
            basePath + "/ui/prefabs/AbyssSelectBuffMenu.prefab",
            basePath + "/ui/prefabs/AbyssStoreMenu.prefab",
            basePath + "/ui/prefabs/AbyssCheckReset.prefab",
            basePath + "/ui/prefabs/AbyssHelpMenu.prefab",
            basePath + "/ui/abyss/BuffWindow.prefab",
            basePath + "/ui/spirte/AbyssBuffBank.png",
            basePath + "/AbyssBuffData.json",
            "Assets/Assets/BringBackAchivements/Fonts/English SDF.asset"
        };

        var allAssets = new List<string>();
        foreach (var path in candidateAssets)
        {
            if (File.Exists(path))
                allAssets.Add(path);
        }

        string outDir = "BuildBundles";
        if (!Directory.Exists(outDir))
            Directory.CreateDirectory(outDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = "abyss_s2_ui.bundle",
            assetNames = allAssets.ToArray()
        };

        BuildPipeline.BuildAssetBundles(
            outDir,
            new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression,
            BuildTarget.StandaloneWindows64);

        EditorUtility.RevealInFinder(Path.Combine(outDir, "abyss_s2_ui.bundle"));
    }
}
#endif
