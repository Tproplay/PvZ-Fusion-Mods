#if UNITY_EDITOR
using System.IO;
using UnityEditor;

public static class BuildAbyssBundle
{
    [MenuItem("BringBackAbyss/Build AssetBundle (Windows)")]
    public static void Build()
    {
        string[] assetPaths = new[]
        {
            "Assets/Resources/ui/prefabs/AbyssMenu.prefab",
            "Assets/Resources/ui/prefabs/AbyssMenu2.prefab",
            "Assets/Resources/ui/prefabs/AbyssBagMenu.prefab",
            "Assets/Resources/ui/prefabs/AbyssCheckInBag.prefab",
            "Assets/Resources/ui/prefabs/AbyssCheckReset.prefab",
            "Assets/Resources/ui/prefabs/AbyssCheckSellBuff.prefab",
            "Assets/Resources/ui/prefabs/AbyssDevelopMenu.prefab",
            "Assets/Resources/ui/prefabs/AbyssHelpMenu.prefab",
            "Assets/Resources/ui/prefabs/AbyssSelectDifficulty.prefab",
            "Assets/Resources/ui/prefabs/AbyssSettlementMenu.prefab",
            "Assets/Resources/ui/prefabs/AbyssStoreMenu.prefab",
            "Assets/Resources/ui/abyss/BuffIcon.prefab",
            "Assets/Resources/ui/abyss/DevelopCard.prefab",
            "Assets/Resources/ui/spirte/AbyssBuffBank.png",
            "Assets/Resources/ui/spirte/深渊入口.prefab",
            "Assets/Resources/ui/spirte/深渊入口.png"
        };

        var iconGuids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Resources/ui/abyss/icons" });
        var allAssets = new System.Collections.Generic.List<string>(assetPaths);
        foreach (var guid in iconGuids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!allAssets.Contains(p))
                allAssets.Add(p);
        }

        string outDir = "BuildBundles";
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
            BuildTarget.StandaloneWindows64);

        EditorUtility.RevealInFinder(Path.Combine(outDir, "abyss_ui.bundle"));
    }
}
#endif
