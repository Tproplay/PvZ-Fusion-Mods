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
        if (Season2.AbyssS2Manager.IsActive)
        {
            _levelStartTime = Time.realtimeSinceStartup;
            if (InGameUI.Instance != null)
            {
                string? ln = GetActiveLevelName();
                if (ln != null) CallNativeSetLevelName(InGameUI.Instance, ln);
                ApplyLevelNames(InGameUI.Instance, activateLevelName1: true, activateLevelName2: false);
                Season2.AbyssS2Manager.UpdatePlantCounterHUD(InGameUI.Instance, force: true);
            }
            return;
        }
        if (!AbyssManager.Instance.IsInOldAbyss) return;
        _levelStartTime = Time.realtimeSinceStartup;
        AbyssS1.ResetFloorState();
        AbyssManager.Instance.LevelSettings(__instance, AbyssManager.Instance.CurrentLevel);

        if (InGameUI.Instance != null)
        {
            string? ln = GetActiveLevelName();
            if (ln != null) CallNativeSetLevelName(InGameUI.Instance, ln);
            ApplyLevelNames(InGameUI.Instance, activateLevelName1: true, activateLevelName2: false);
        }

        int floor = AbyssS1.CurrentFloor;
        string intro = AbyssManager.Instance.EnvironmentDescription.TryGetValue(floor, out var desc) && !string.IsNullOrEmpty(desc)
            ? AbyssLocalization.T($"Abyss: Level {floor}\n{desc}", $"深渊：第{floor}关\n{desc}")
            : AbyssLocalization.T($"Abyss: Level {floor}", $"深渊：第{floor}关");
        ShowInGameText(intro, 5f);
    }

    internal static string? GetActiveLevelName()
    {
        if (AbyssS1.IsActive)
            return AbyssLocalization.T($"Abyss: Level {AbyssS1.CurrentFloor}", $"深渊：第{AbyssS1.CurrentFloor}关");
        if (Season2.AbyssS2Manager.IsActive)
            return AbyssLocalization.T($"Abyss S2: Level {Season2.AbyssS2Manager.CurrentFloor}", $"深渊 S2：第{Season2.AbyssS2Manager.CurrentFloor}关");
        return null;
    }

    internal static void CallNativeSetLevelName(InGameUI ui, string name)
    {
        try
        {
            InGameUISetLevelNamePatch.Bypass = true;
            ui.SetLevelName(name);
            Core.LogInfo($"[LevelName] Called native InGameUI.SetLevelName('{name}')");
        }
        catch (System.Exception ex)
        {
            Core.LogWarning($"[LevelName] Native SetLevelName failed: {ex.Message}");
        }
        finally
        {
            InGameUISetLevelNamePatch.Bypass = false;
        }
    }

    private static void SetLevelText(TextMeshProUGUI? tmp, string text, bool activate)
    {
        if (tmp == null) return;
        tmp.text = text;
        tmp.havePropertiesChanged = true;
        tmp.ForceMeshUpdate(true, true);

        var children = tmp.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (children != null)
        {
            foreach (var child in children)
            {
                if (child == null) continue;
                child.text = text;
                child.havePropertiesChanged = true;
                child.ForceMeshUpdate(true, true);
                if (activate)
                {
                    child.enabled = true;
                    child.gameObject.SetActive(true);
                    var cc = child.color;
                    if (cc.a <= 0.01f)
                    {
                        cc.a = 1f;
                        child.color = cc;
                    }
                }
            }
        }

        if (activate)
        {
            tmp.enabled = true;
            tmp.gameObject.SetActive(true);
            var c = tmp.color;
            if (c.a <= 0.01f)
            {
                c.a = 1f;
                tmp.color = c;
            }
        }
    }

    internal static void RestoreIfCleared(InGameUI ui, string levelName)
    {
        bool inPlay = GameAPP.theGameStatus == GameStatus.InGame || GameAPP.theGameStatus == GameStatus.Pause;
        if (ui.LevelName1 != null && ui.LevelName1.text != levelName)
            SetLevelText(ui.LevelName1, levelName, false);
        if (ui.LevelName2 != null)
        {
            if (ui.LevelName2.text != levelName)
                SetLevelText(ui.LevelName2, levelName, false);
            if (!inPlay && ui.LevelName2.gameObject.activeSelf)
                ui.LevelName2.gameObject.SetActive(false);
        }
        if (ui.LevelName3 != null && ui.LevelName3.text != levelName)
            SetLevelText(ui.LevelName3, levelName, false);
    }

    internal static void ApplyLevelNames(InGameUI ui, bool activateLevelName1 = false, bool activateLevelName2 = false)
    {
        if (ui == null) return;
        string? levelName = GetActiveLevelName();
        if (levelName == null) return;

        SetLevelText(ui.LevelName1, levelName, activateLevelName1);
        SetLevelText(ui.LevelName2, levelName, activateLevelName2);
        SetLevelText(ui.LevelName3, levelName, false);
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
    internal static bool Bypass;

    private static void Prefix(ref string name)
    {
        if (_updating || Bypass) return;
        string? levelName = BoardStartPatch.GetActiveLevelName();
        if (levelName != null)
        {
            Core.LogInfo($"[LevelName] SetLevelName Prefix intercepted '{name}' -> '{levelName}'");
            name = levelName;
        }
    }

    private static void Postfix(InGameUI __instance)
    {
        if (_updating || Bypass || __instance == null || BoardStartPatch.GetActiveLevelName() == null) return;
        _updating = true;
        try
        {
            BoardStartPatch.ApplyLevelNames(__instance, activateLevelName1: true, activateLevelName2: false);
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
        if (__instance == null || BoardStartPatch.GetActiveLevelName() == null) return;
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
        if (theLevelType == Season2.AbyssS2Manager.LevelTypeId || Season2.AbyssS2Manager.IsActive)
        {
            __result = Season2.AbyssS2Manager.GetSceneType(theLevelNumber > 0 ? theLevelNumber : Season2.AbyssS2Manager.CurrentFloor);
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
        string? levelName = BoardStartPatch.GetActiveLevelName();
        if (levelName != null && InGameUI.Instance != null)
            BoardStartPatch.RestoreIfCleared(InGameUI.Instance, levelName);
        if (Season2.AbyssS2Manager.IsActive && InGameUI.Instance != null)
            Season2.AbyssS2Manager.UpdatePlantCounterHUD(InGameUI.Instance);
        if (!AbyssManager.Instance.IsInOldAbyss) return;
        AbyssManager.Instance.AbyssUpdate(__instance);
    }
}

[HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
public static class CreatePlantSetPlantPatch
{
    private static bool Prefix(PlantType theSeedType, bool isFreeSet, ref Plant? __result)
    {
        if (Season2.AbyssS2Manager.IsActive && !isFreeSet && Board.Instance != null)
        {
            var s2Plants = Lawnf.GetAllPlants();
            int s2Count = s2Plants != null ? s2Plants.Count : 0;
            if (s2Count >= Season2.AbyssS2Manager.MaxPlantCount)
            {
                GameAPP.PlaySound(26, 0.5f, 1f);
                BoardStartPatch.ShowInGameText(AbyssLocalization.T(
                    $"Plant limit reached ({Season2.AbyssS2Manager.MaxPlantCount})",
                    $"植物数量已达上限（{Season2.AbyssS2Manager.MaxPlantCount}）"), 2.5f);
                __result = null;
                return false;
            }
            return true;
        }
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
        if (__result == null) return;
        if (AbyssManager.Instance.IsInOldAbyss)
            AbyssManager.Instance.ReinforcePlant(__result);
        else if (Season2.AbyssS2Manager.IsActive)
            Season2.AbyssS2Manager.ReinforcePlant(__result);
    }
}

[HarmonyPatch(typeof(Plant), "Start")]
public static class PlantStartPatch
{
    private static void Postfix(Plant __instance)
    {
        if (__instance == null) return;
        if (AbyssManager.Instance.IsInOldAbyss)
            AbyssManager.Instance.ReinforcePlant(__instance);
        else if (Season2.AbyssS2Manager.IsActive)
            Season2.AbyssS2Manager.ReinforcePlant(__instance);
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
        bool isS1 = level == AbyssS1.LevelTypeId || AbyssS1.IsActive;
        bool isS2 = level == Season2.AbyssS2Manager.LevelTypeId || Season2.AbyssS2Manager.IsActive;
        if (!isS1 && !isS2) return true;

        _bypassRecursion = true;
        try
        {
            // Grab a clean modern LevelData instance (NewAdvanture 1) and reconfigure it for Abyss S1/S2
            if (GameLevelMgr.TryGetLevelData(LevelType.NewAdvanture, 1, out var baseData) && baseData != null)
            {
                if (isS2)
                    Season2.AbyssS2Manager.ConfigureLevelData(baseData);
                else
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
        if (!__result || levelData == null) return;
        if (AbyssS1.IsActive)
            AbyssS1.ConfigureLevelData(levelData);
        else if (Season2.AbyssS2Manager.IsActive)
            Season2.AbyssS2Manager.ConfigureLevelData(levelData);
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
        if (AbyssS1.IsActive)
        {
            AbyssS1.HandleFloorVictory();
            return false;
        }
        if (Season2.AbyssS2Manager.IsActive)
        {
            Season2.AbyssS2Manager.HandleFloorVictory();
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(PrizeMgr), nameof(PrizeMgr.Clicked))]
public static class AbyssS1PrizeVictoryPatch
{
    private static bool Prefix()
    {
        if (AbyssS1.IsActive)
        {
            AbyssS1.HandleFloorVictory();
            return false;
        }
        if (Season2.AbyssS2Manager.IsActive)
        {
            Season2.AbyssS2Manager.HandleFloorVictory();
            return false;
        }
        return true;
    }
}
