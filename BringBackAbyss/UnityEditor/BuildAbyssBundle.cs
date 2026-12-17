#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;

public static class BuildAbyssBundle
{
    private const string DataRoot = @"C:\Users\Tproplay\Desktop\Visual studio\PvZ Fusion Mods\BringBackAbyss\Data";

    [MenuItem("BringBackAbyss/Build Abyss S1 AssetBundle (Windows)")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "BuildBundles/Windows", "Windows");

    [MenuItem("BringBackAbyss/Build Abyss S1 AssetBundle (Android)")]
    public static void BuildAndroid() => Build(BuildTarget.Android, "BuildBundles/Android", "Android");

    [MenuItem("BringBackAbyss/Build All Bundles (Windows)")]
    public static void BuildAllWindows()
    {
        BuildWindows();
        BuildAbyssS2Bundle.BuildWindows();
    }

    [MenuItem("BringBackAbyss/Build All Bundles (Android)")]
    public static void BuildAllAndroid()
    {
        BuildAndroid();
        BuildAbyssS2Bundle.BuildAndroid();
    }

    public static void Build(BuildTarget target, string outDir, string platformFolder)
    {
        const string basePath = "Assets/Assets/BringBackAbyss/Season1/Resources";
        string[] candidateAssets = new[]
        {
            basePath + "/ui/prefabs/AbyssMenu.prefab",
            basePath + "/ui/prefabs/AbyssMenu2.prefab",
            basePath + "/ui/prefabs/AbyssBagMenu.prefab",
            basePath + "/ui/prefabs/AbyssCheckInBag.prefab",
            basePath + "/ui/prefabs/AbyssCheckReset.prefab",
            basePath + "/ui/prefabs/AbyssCheckSellBuff.prefab",
            basePath + "/ui/prefabs/AbyssDevelopMenu.prefab",
            basePath + "/ui/prefabs/AbyssHelpMenu.prefab",
            basePath + "/ui/prefabs/AbyssSelectDifficulty.prefab",
            basePath + "/ui/prefabs/AbyssSettlementMenu.prefab",
            basePath + "/ui/prefabs/AbyssStoreMenu.prefab",
            basePath + "/ui/abyss/BuffIcon.prefab",
            basePath + "/ui/abyss/DevelopCard.prefab",
            basePath + "/ui/spirte/AbyssBuffBank.png",
            basePath + "/ui/spirte/深渊入口.prefab",
            basePath + "/ui/spirte/深渊入口.png"
        };

        var allAssets = new List<string>();
        foreach (var path in candidateAssets)
        {
            if (File.Exists(path))
                allAssets.Add(path);
        }

        string iconsDir = basePath + "/ui/abyss/icons";
        if (Directory.Exists(iconsDir))
        {
            var iconGuids = AssetDatabase.FindAssets("t:Sprite", new[] { iconsDir });
            foreach (var guid in iconGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!allAssets.Contains(p))
                    allAssets.Add(p);
            }
        }

        if (!Directory.Exists(outDir))
            Directory.CreateDirectory(outDir);

        var build = new AssetBundleBuild
        {
            assetBundleName = "abyss_ui.bundle",
            assetNames = allAssets.ToArray()
        };

        BuildPipeline.BuildAssetBundles(
            outDir,
            new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression,
            target);

        string builtPath = Path.Combine(outDir, "abyss_ui.bundle");
        string destDir = Path.Combine(DataRoot, platformFolder);
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        string destPath = Path.Combine(destDir, "abyss_ui.bundle");
        File.Copy(builtPath, destPath, true);
        EditorUtility.RevealInFinder(destPath);
    }
}
#endif
