using System;
using System.Collections.Generic;
using BringBackAbyss.Data;
using BringBackAbyss.UI;
using UnityEngine;

namespace BringBackAbyss.Season2;

public static class AbyssS2Manager
{
    public const LevelType LevelTypeId = (LevelType)98;

    public static bool IsActive { get; set; }
    public static int CurrentFloor { get; set; } = 1;
    public static AbyssS2HardMode HardMode { get; set; } = AbyssS2HardMode.Default;
    public static bool OpenSeason2OnMainMenu { get; set; }

    private static TextMeshProUGUI? _plantCounterText;
    private static InGameUI? _shiftedUI;
    private static float _nextCounterUpdate;

    private static void ShiftBottomLeftButtons(InGameUI ui)
    {
        if (_shiftedUI == ui) return;
        _shiftedUI = ui;

        const float offsetY = 115f;
        var parent = ui.BackToMenu != null ? ui.BackToMenu.transform.parent : null;
        if (parent != null && parent != ui.transform &&
            (ui.SlowTrigger == null || ui.SlowTrigger.transform.parent == parent))
        {
            var layout = parent.GetComponent<UnityEngine.UI.LayoutGroup>();
            if (layout != null)
            {
                layout.padding.bottom += (int)offsetY;
                layout.enabled = false;
                layout.enabled = true;
                return;
            }
            var prt = parent.GetComponent<RectTransform>();
            if (prt != null)
            {
                prt.anchoredPosition += new Vector2(0f, offsetY);
                return;
            }
        }

        if (ui.BackToMenu != null)
        {
            var rt = ui.BackToMenu.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition += new Vector2(0f, offsetY);
        }
        if (ui.SlowTrigger != null)
        {
            var rt = ui.SlowTrigger.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition += new Vector2(0f, offsetY);
        }
    }

    public static void UpdatePlantCounterHUD(InGameUI? ui, bool force = false)
    {
        if (!IsActive || ui == null) return;
        if (!force && Time.realtimeSinceStartup < _nextCounterUpdate) return;
        _nextCounterUpdate = Time.realtimeSinceStartup + 0.25f;

        bool inPlay = GameAPP.theGameStatus == GameStatus.InGame || GameAPP.theGameStatus == GameStatus.Pause;
        if (inPlay)
            ShiftBottomLeftButtons(ui);

        if (_plantCounterText == null)
        {
            var go = new GameObject("AbyssS2PlantCounter");
            go.transform.SetParent(ui.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(18f, 18f);
            rt.sizeDelta = new Vector2(360f, 110f);

            _plantCounterText = go.AddComponent<TextMeshProUGUI>();
            var font = AbyssUIRegistry.GetGameFont();
            if (font != null)
            {
                _plantCounterText.font = font;
                if (font.material != null)
                    _plantCounterText.fontSharedMaterial = font.material;
            }
            _plantCounterText.fontSize = 24f;
            _plantCounterText.alignment = TextAlignmentOptions.BottomLeft;
            _plantCounterText.color = new Color(0.95f, 0.80f, 0.30f, 1f);
            _plantCounterText.raycastTarget = false;
            _plantCounterText.enableWordWrapping = false;
        }

        if (_plantCounterText.gameObject.activeSelf != inPlay)
            _plantCounterText.gameObject.SetActive(inPlay);

        if (!inPlay) return;

        int total = 0;
        var all = Lawnf.GetAllPlants();
        if (all != null) total = all.Count;

        string text = AbyssLocalization.T(
            $"Normal Plants: {total}/{MaxPlantCount}\nAdvanced Plants: 0/{SuperPlantCount}\nOdyssey Plants: 0/{UltiPlantCount}",
            $"普通植物：{total}/{MaxPlantCount}\n进阶植物：0/{SuperPlantCount}\n究极植物：0/{UltiPlantCount}");

        if (_plantCounterText.text != text)
        {
            _plantCounterText.text = text;
            _plantCounterText.ForceMeshUpdate(true, true);
        }
    }

    public static void DestroyPlantCounterHUD()
    {
        if (_plantCounterText != null)
        {
            UnityEngine.Object.Destroy(_plantCounterText.gameObject);
            _plantCounterText = null;
        }
    }

    public static int CheckPoint => ((Math.Clamp(AbyssS2SaveManager.Current.arrivedLevel, 1, 30) - 1) / 5) * 5 + 1;

    public static int MaxPlantCount => 30 + 2 * Math.Max(0, AbyssS2SaveManager.Current.arrivedLevel - 1);
    public static int SuperPlantCount => Math.Max(0, AbyssS2SaveManager.Current.arrivedLevel - 1);
    public static int UltiPlantCount => Math.Max(0, AbyssS2SaveManager.Current.arrivedLevel - 11);

    // Exact 20-floor cycle decompiled from v3.4.2 AbyssManager.GetSceneType(int level)
    public static SceneType GetSceneType(int level)
    {
        return ((level - 1) % 20) switch
        {
            0 or 5 => SceneType.Day,
            1 or 6 => SceneType.Night,
            2 or 7 => SceneType.Snow,
            3 or 8 => SceneType.LavaBeach,
            4 or 9 => SceneType.Roof,
            10 or 15 => SceneType.Pool,
            11 or 16 => SceneType.NightPool,
            12 or 17 => SceneType.ReversalPool,
            13 or 18 => SceneType.BigPool,
            14 or 19 => SceneType.Roof_Pool,
            _ => SceneType.Day
        };
    }

    public static int GetMaxWave(int level)
    {
        if (level <= 5) return 20;
        if (level <= 15) return 30;
        return 40;
    }

    public static List<AbyssS2EnvironmentType> GetEnvironments(int level)
    {
        var list = new List<AbyssS2EnvironmentType>();
        if (level >= 1) list.Add(AbyssS2EnvironmentType.MoreZombies);
        if (level >= 2) list.Add(AbyssS2EnvironmentType.FastZombie);
        if (level >= 4) list.Add(AbyssS2EnvironmentType.FastAppear);
        if (level >= 6) list.Add(AbyssS2EnvironmentType.StrongDefence);
        if (level >= 10) list.Add(AbyssS2EnvironmentType.ZombieMoreHealth);
        if (level >= 14) list.Add(AbyssS2EnvironmentType.ZombieMoreDamage);
        if (level >= 18) list.Add(AbyssS2EnvironmentType.ZombieStar);
        if (level >= 22) list.Add(AbyssS2EnvironmentType.PlantInjury);
        if (level >= 26) list.Add(AbyssS2EnvironmentType.ZombieRecover);
        if (level >= 28) list.Add(AbyssS2EnvironmentType.ZombieSplit);
        return list;
    }

    public static void ConfigureLevelData(GameLevelData data)
    {
        if (data == null) return;
        data.SceneType = GetSceneType(CurrentFloor);
        data.MaxWave = GetMaxWave(CurrentFloor);
        data.LevelNumber = CurrentFloor;
        data.Name = AbyssLocalization.T($"Abyss S2: Level {CurrentFloor}", $"深渊S2：第{CurrentFloor}关");
    }

    public static void EnterFloor(int level, AbyssS2HardMode mode)
    {
        CurrentFloor = Math.Clamp(level, 1, 30);
        HardMode = mode;
        IsActive = true;

        AbyssS2UI.CloseAll();
        AbyssUIRegistry.CloseAll();

        GameAPP.theBoardType = LevelTypeId;
        GameAPP.theBoardLevel = CurrentFloor;

        UIMgr.EnterGame(LevelTypeId, CurrentFloor, -1, null);
        CursorChange.SetDefaultCursor();
    }

    public static void HandleFloorVictory()
    {
        if (!IsActive) return;

        var save = AbyssS2SaveManager.Current;
        int reward = 100 + CurrentFloor * 25 + ((int)HardMode * 50);
        save.money += reward;

        if (CurrentFloor >= save.arrivedLevel && save.arrivedLevel < 30)
            save.arrivedLevel = CurrentFloor + 1;

        AbyssS2SaveManager.Save();

        IsActive = false;
        OpenSeason2OnMainMenu = true;
        GameAPP.theBoardType = LevelType.Nothing;
        UIMgr.EnterMainMenu();
    }

    public static void ReinforcePlant(Plant plant)
    {
        if (!IsActive || plant == null) return;
        var buffs = AbyssS2SaveManager.Current.buffs;

        float dmgBonus = 0f;
        if (buffs.TryGetValue(AbyssS2Buff.通用_强力, out var strong) && strong > 0)
            dmgBonus += 0.25f * strong;
        if (buffs.TryGetValue(AbyssS2Buff.通用_专注, out var focus) && focus > 0)
            dmgBonus += 0.15f * focus;

        if (dmgBonus > 0f && plant.damageAdder != null)
        {
            try { plant.ModifyDamage(PlantDamageAdder.AbyssBuff, dmgBonus, true, new Il2CppSystem.Nullable<float>()); } catch { }
        }
    }

    public static void ResetProgress()
    {
        AbyssS2SaveManager.Current.Reset();
        AbyssS2SaveManager.Save();
    }

    public static void BackToCheckPoint()
    {
        CurrentFloor = CheckPoint;
    }

    public static void AddBuff(AbyssS2Buff buff)
    {
        var d = AbyssS2SaveManager.Current;
        if (d.buffs.ContainsKey(buff))
            d.buffs[buff]++;
        else
            d.buffs[buff] = 1;
        AbyssS2SaveManager.Save();
    }

    public static List<AbyssS2Buff> GetBuffPool()
    {
        AbyssS2BuffDatabase.EnsureLoaded();
        var pool = new List<AbyssS2Buff>();
        var fav = AbyssS2SaveManager.Current.favoriteType;

        foreach (AbyssS2Buff b in Enum.GetValues(typeof(AbyssS2Buff)))
        {
            pool.Add(b);
            if (fav != AbyssS2BuffType.None && AbyssS2BuffDatabase.GetBuffType(b) == fav)
                pool.Add(b); // Double weight for favorite elemental type
        }
        return pool;
    }
}
