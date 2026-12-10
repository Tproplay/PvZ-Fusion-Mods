using BringBackAbyss.Data;
using BringBackAbyss.Systems;
using BringBackAbyss.UI;
using HarmonyLib;
using UnityEngine;

namespace BringBackAbyss.Patches;

[HarmonyPatch(typeof(Board), "Start")]
public static class BoardStartPatch
{
    private static float _levelStartTime;

    public static float ElapsedSeconds => Time.realtimeSinceStartup - _levelStartTime;

    private static void Postfix(Board __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss) return;
        _levelStartTime = Time.realtimeSinceStartup;
        AbyssS1.ResetFloorState();
        AbyssManager.Instance.LevelSettings(__instance, AbyssManager.Instance.CurrentLevel);

        if (InGameUI.Instance != null)
        {
            ApplyLevelNames(InGameUI.Instance, activateLevelName1: false, activateLevelName2: true);
        }

        int floor = AbyssS1.CurrentFloor;
        string intro = AbyssManager.Instance.EnvironmentDescription.TryGetValue(floor, out var desc) && !string.IsNullOrEmpty(desc)
            ? AbyssLocalization.T($"Abyss: Level {floor}\n{desc}", $"深渊：第{floor}关\n{desc}")
            : AbyssLocalization.T($"Abyss: Level {floor}", $"深渊：第{floor}关");
        ShowInGameText(intro, 5f);
    }

    internal static void ApplyLevelNames(InGameUI ui, bool activateLevelName1 = false, bool activateLevelName2 = false)
    {
        if (ui == null) return;
        string levelName = AbyssLocalization.T(
            $"Abyss: Level {AbyssS1.CurrentFloor}",
            $"深渊：第{AbyssS1.CurrentFloor}关");
        if (ui.LevelName1 != null)
        {
            AbyssLocalization.SetAllTexts(ui.LevelName1.transform, levelName);
            if (activateLevelName1) ui.LevelName1.gameObject.SetActive(true);
        }
        if (ui.LevelName2 != null)
        {
            AbyssLocalization.SetAllTexts(ui.LevelName2.transform, levelName);
            if (activateLevelName2) ui.LevelName2.gameObject.SetActive(true);
        }
        if (ui.LevelName3 != null) AbyssLocalization.SetAllTexts(ui.LevelName3.transform, levelName);
        if (ui.levelNameText != null)
        {
            foreach (var t in ui.levelNameText)
            {
                if (t != null) t.text = levelName;
            }
        }
    }

    internal static void ShowInGameText(string text, float time)
    {
        try
        {
            var asm = typeof(Board).Assembly;
            var type = asm.GetType("Il2CppCore.InGameText")
                ?? asm.GetType("Core.InGameText")
                ?? asm.GetType("Il2Cpp.InGameText");
            if (type == null) return;
            var instProp = type.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            var inst = instProp?.GetValue(null);
            if (inst == null) return;
            var showMethod = type.GetMethod("ShowText", new[] { typeof(string), typeof(float), typeof(bool), typeof(float) });
            showMethod?.Invoke(inst, new object[] { text, time, false, -400f });
        }
        catch { }
    }
}

[HarmonyPatch(typeof(InGameUI), nameof(InGameUI.SetLevelName))]
public static class InGameUISetLevelNamePatch
{
    private static bool _updating;

    private static void Prefix(ref string name)
    {
        if (_updating || !AbyssS1.IsActive) return;
        name = AbyssLocalization.T(
            $"Abyss: Level {AbyssS1.CurrentFloor}",
            $"深渊：第{AbyssS1.CurrentFloor}关");
    }

    private static void Postfix(InGameUI __instance)
    {
        if (_updating || !AbyssS1.IsActive || __instance == null) return;
        _updating = true;
        try
        {
            BoardStartPatch.ApplyLevelNames(__instance);
        }
        finally
        {
            _updating = false;
        }
    }
}

[HarmonyPatch(typeof(InGameUI), "Awake")]
public static class InGameUIAwakeLevelNamePatch
{
    private static void Postfix(InGameUI __instance)
    {
        if (!AbyssS1.IsActive || __instance == null) return;
        BoardStartPatch.ApplyLevelNames(__instance, activateLevelName1: true, activateLevelName2: false);
    }
}

[HarmonyPatch(typeof(UIMgr), nameof(UIMgr.GetSceneType))]
public static class UIMgrGetSceneTypePatch
{
    private static bool Prefix(LevelType theLevelType, int theLevelNumber, ref SceneType __result)
    {
        if (theLevelType == AbyssS1.LevelTypeId || AbyssS1.IsActive)
        {
            __result = AbyssManager.GetS1SceneType(theLevelNumber > 0 ? theLevelNumber : AbyssS1.CurrentFloor);
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(Board), "Update")]
public static class BoardUpdatePatch
{
    private static void Postfix(Board __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss) return;
        AbyssManager.Instance.AbyssUpdate(__instance);
    }
}

[HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
public static class CreatePlantSetPlantPatch
{
    private static bool Prefix(PlantType theSeedType, bool isFreeSet, ref Plant? __result)
    {
        if (!AbyssS1.IsActive || isFreeSet || Board.Instance == null) return true;
        var mgr = AbyssManager.Instance;
        var board = Board.Instance;

        var allPlants = Lawnf.GetAllPlants();
        int plantCount = allPlants != null ? allPlants.Count : 0;
        if (mgr.maxPlantCount > 0 && plantCount >= mgr.maxPlantCount)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            BoardStartPatch.ShowInGameText(AbyssLocalization.T(
                $"Plant limit reached ({mgr.maxPlantCount})",
                $"植物数量已达上限（{mgr.maxPlantCount}）"), 2.5f);
            __result = null;
            return false;
        }

        if (Lawnf.IsUltiPlant(theSeedType) && mgr.ultiPlantCount >= 0 && Lawnf.GetUltiPlantCount(board) >= mgr.ultiPlantCount)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            BoardStartPatch.ShowInGameText(AbyssLocalization.T(
                $"Ultimate plant limit reached ({mgr.ultiPlantCount})",
                $"究极植物数量已达上限（{mgr.ultiPlantCount}）"), 2.5f);
            __result = null;
            return false;
        }

        if (Lawnf.IsSuperPlant(theSeedType) && mgr.superPlantCount >= 0 && Lawnf.GetSuperPlantCount(board) >= mgr.superPlantCount)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            BoardStartPatch.ShowInGameText(AbyssLocalization.T(
                $"Super plant limit reached ({mgr.superPlantCount})",
                $"超级植物数量已达上限（{mgr.superPlantCount}）"), 2.5f);
            __result = null;
            return false;
        }

        return true;
    }

    private static void Postfix(Plant __result)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __result == null) return;
        AbyssManager.Instance.ReinforcePlant(__result);
    }
}

[HarmonyPatch(typeof(Plant), "Start")]
public static class PlantStartPatch
{
    private static void Postfix(Plant __instance)
    {
        if (!AbyssManager.Instance.IsInOldAbyss || __instance == null) return;
        AbyssManager.Instance.ReinforcePlant(__instance);
    }
}

// Provide our standalone AbyssS1 LevelData when GameLevel.LevelManager.TryGetLevelData is called
[HarmonyPatch]
public static class S1LevelDataOverridePatch
{
    private static bool _bypassRecursion;

    private static System.Reflection.MethodBase? TargetMethod()
    {
        foreach (var m in typeof(GameLevelMgr).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            if (m.Name == nameof(GameLevelMgr.TryGetLevelData) && m.GetParameters().Length == 3)
                return m;
        }
        return null;
    }

    private static bool Prefix(LevelType level, int levelNumber, ref GameLevelData? levelData, ref bool __result)
    {
        if (_bypassRecursion) return true;
        if (level != AbyssS1.LevelTypeId && !AbyssS1.IsActive) return true;

        _bypassRecursion = true;
        try
        {
            // Grab a clean modern LevelData instance (NewAdvanture 1) and reconfigure it for AbyssS1
            if (GameLevelMgr.TryGetLevelData(LevelType.NewAdvanture, 1, out var baseData) && baseData != null)
            {
                AbyssS1.ConfigureLevelData(baseData);
                levelData = baseData;
                __result = true;
                return false;
            }
        }
        finally
        {
            _bypassRecursion = false;
        }

        return true;
    }
}

[HarmonyPatch]
public static class S1LevelDataOverride1ArgPatch
{
    private static void Postfix(ref bool __result, ref GameLevelData levelData)
    {
        if (!AbyssS1.IsActive || !__result || levelData == null) return;
        AbyssS1.ConfigureLevelData(levelData);
    }

    private static System.Reflection.MethodBase? TargetMethod()
    {
        foreach (var m in typeof(GameLevelMgr).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            if (m.Name == nameof(GameLevelMgr.TryGetLevelData) && m.GetParameters().Length == 1)
                return m;
        }
        return null;
    }
}

[HarmonyPatch(typeof(GameBoardVictory), nameof(GameBoardVictory.Win))]
public static class AbyssS1VictoryPatch
{
    private static bool Prefix()
    {
        if (!AbyssS1.IsActive) return true;
        AbyssS1.HandleFloorVictory();
        return false;
    }
}

[HarmonyPatch(typeof(PrizeMgr), nameof(PrizeMgr.Clicked))]
public static class AbyssS1PrizeVictoryPatch
{
    private static bool Prefix()
    {
        if (!AbyssS1.IsActive) return true;
        AbyssS1.HandleFloorVictory();
        return false;
    }
}
