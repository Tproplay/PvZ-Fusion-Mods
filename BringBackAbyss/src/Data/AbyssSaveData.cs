using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;

namespace BringBackAbyss.Data;

[Serializable]
public class AbyssData
{
    public AbyssBuff theBuffType { get; set; }
    public int count { get; set; }
}

[Serializable]
public class OldAbyssPlantLevel
{
    public PlantType thePlantType { get; set; }
    public int level { get; set; }
}

public struct AbyssStatistic
{
    public int plantCount;
    public int superPlantCount;
    public int ultiPlantCount;
}

[Serializable]
public class AbyssSavePayload
{
    public int arrivedAbyssLevel { get; set; } = 1;
    public int money { get; set; } = 2000;
    public int refreshCount { get; set; } = 5;
    public AbyssHardMode hardMode { get; set; } = AbyssHardMode.Normal;
    public List<AbyssData> abyssDatas { get; set; } = new();
    public List<AbyssData> abyssBagDatas { get; set; } = new();
    public List<OldAbyssPlantLevel> abyssPlantLevels { get; set; } = new();
    public List<AbyssBuff> shopBuffs { get; set; } = new();
    public bool[] shopBuffsSold { get; set; } = new bool[3];
}

public static class AbyssSaveManager
{
    private static readonly string SavePath = Path.Combine(
        Application.persistentDataPath,
        "BringBackAbyss.json");

    public static AbyssSavePayload Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                string json = File.ReadAllText(SavePath);
                var loaded = JsonSerializer.Deserialize<AbyssSavePayload>(json);
                if (loaded != null)
                {
                    Current = loaded;
                    if (Current.shopBuffsSold == null || Current.shopBuffsSold.Length != 3)
                        Current.shopBuffsSold = new bool[3];
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Core.LogWarning($"Failed to load BringBackAbyss save: {ex.Message}");
        }

        Current = new AbyssSavePayload();
    }

    public static void Save()
    {
        try
        {
            var mgr = Systems.AbyssManager.Instance;
            if (mgr != null)
            {
                Current.money = mgr.money;
                Current.refreshCount = mgr.refreshCount;
                Current.hardMode = mgr.hardMode;
                Current.abyssDatas = mgr.DicToList(false);
                Current.abyssBagDatas = mgr.DicToList(true);
                Current.abyssPlantLevels = mgr.DicToListLevel();
                Current.shopBuffs = new List<AbyssBuff>(mgr.buffs);
                Current.shopBuffsSold = (bool[])mgr.buffsSold.Clone();
            }

            string? dir = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SavePath, json);
        }
        catch (Exception ex)
        {
            Core.LogWarning($"Failed to save BringBackAbyss save: {ex.Message}");
        }
    }
}
