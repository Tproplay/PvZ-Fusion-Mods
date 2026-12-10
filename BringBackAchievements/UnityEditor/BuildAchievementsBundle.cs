#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;

public static class BuildAchievementsBundle
{
    [MenuItem("BringBackAchievements/Build AssetBundle (Windows)")]
    public static void Build()
    {
        string[] assetPaths = new[]
        {
            "Assets/Resources/ui/prefabs/AchievementMenu.prefab",
            "Assets/Resources/ui/CompleteAchievement.prefab",
            "Assets/Resources/ui/ingamemenu/Achievement_text.prefab",
            "Assets/Resources/image/Achievement.prefab",
            "Assets/Resources/image/Achievement.png",
            "Assets/Resources/image/Achievement_0.png"
        };

        var allAssets = new List<string>();
        foreach (string p in assetPaths)
        {
            if (File.Exists(p) && !allAssets.Contains(p))
                allAssets.Add(p);
        }

        string outDir = "BuildBundles";
        if (!Directory.Exists(outDir))
            Directory.CreateDirectory(outDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = "achievement_ui.bundle",
            assetNames = allAssets.ToArray()
        };

        BuildPipeline.BuildAssetBundles(
            outDir,
            new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression,
            BuildTarget.StandaloneWindows64);

        EditorUtility.RevealInFinder(Path.Combine(outDir, "achievement_ui.bundle"));
    }
}
#endif
