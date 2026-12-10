using System.Collections.Generic;
using BringBackAbyss.Data;
using UnityEngine;

namespace BringBackAbyss.Systems;

/// <summary>
/// Dedicated Season 1 Abyss gamemode controller (AbyssS1), independent from v4.2's Season 3 Abyss system.
/// </summary>
public static class AbyssS1
{
    public const LevelType LevelTypeId = (LevelType)99;
    public static bool OpenAbyssMenuOnMainMenu { get; set; }
    private static bool _settledThisFloor;

    public static bool IsActive => AbyssManager.Instance.IsInOldAbyss;
    public static int CurrentFloor => AbyssManager.Instance.CurrentLevel;

    public static void ResetFloorState() => _settledThisFloor = false;

    public static void HandleFloorVictory()
    {
        if (_settledThisFloor) return;
        _settledThisFloor = true;

        int lvl = CurrentFloor;
        bool firstWin = AbyssSaveManager.Current.arrivedAbyssLevel <= lvl;
        int mowers = UnityEngine.Object.FindObjectsOfType<Mower>()?.Length ?? 0;

        Time.timeScale = 0f;
        if (InGameUI.Instance != null) InGameUI.Instance.gameObject.SetActive(false);
        foreach (var m in UnityEngine.Object.FindObjectsOfType<Mower>())
        {
            if (m != null) m.gameObject.SetActive(false);
        }
        foreach (var p in UnityEngine.Object.FindObjectsOfType<PrizeMgr>())
        {
            if (p != null) p.gameObject.SetActive(false);
        }
        if (Board.Instance != null) Board.Instance.gameObject.SetActive(false);

        var go = UI.AbyssUIRegistry.OpenMenu("AbyssSettlementMenu");
        if (go != null)
        {
            var settle = go.GetComponent<UI.AbyssSettlementMenu>();
            settle?.InitSettle(lvl, Patches.BoardStartPatch.ElapsedSeconds, 0, mowers, firstWin);
        }
    }

    public static void EnterFloor(int floor, AbyssHardMode mode)
    {
        var mgr = AbyssManager.Instance;
        mgr.hardMode = mode;
        mgr.IsInOldAbyss = true;
        mgr.CurrentLevel = floor;

        UIMgr.EnterGame(LevelTypeId, floor, -1, null);
        CursorChange.SetDefaultCursor();
    }

    public static void ConfigureLevelData(GameLevelData levelData)
    {
        if (levelData == null) return;
        int floor = CurrentFloor;
        var sceneType = AbyssManager.GetS1SceneType(floor);
        levelData.SceneType = sceneType;
        levelData.MaxWave = AbyssManager.GetS1MaxWave(floor);
        levelData.LevelNumber = floor;
        levelData.Name = AbyssLocalization.T(
            $"Abyss: Level {floor}",
            $"深渊：第{floor}关");

        var spawnList = levelData.SpawnZombies ?? new Il2CppSystem.Collections.Generic.List<ZombieType>();
        spawnList.Clear();
        spawnList.Add(ZombieType.NormalZombie);
        spawnList.Add(ZombieType.ConeZombie);
        spawnList.Add(ZombieType.BucketZombie);
        spawnList.Add(ZombieType.DollDiamond);
        spawnList.Add(ZombieType.CherryPaperZombie);

        if (sceneType == SceneType.Pool || sceneType == SceneType.NightPool)
        {
            spawnList.Add(ZombieType.Dolphinrider);
        }
        else if (sceneType == SceneType.Roof || sceneType == SceneType.NightRoof)
        {
            spawnList.Add(ZombieType.CatapultZombie);
            spawnList.Add(ZombieType.LadderZombie);
        }

        if (floor >= 10)
        {
            spawnList.Add(ZombieType.PolevaulterZombie);
        }

        levelData.SpawnZombies = spawnList;
    }

    public static void ExitToMenu()
    {
        AbyssManager.Instance.IsInOldAbyss = false;
    }
}
