using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BringBackAbyss.Season2;

public sealed class AbyssS2SaveData
{
    public int arrivedLevel = 1;
    public int money = 0;
    public AbyssS2BuffType favoriteType = AbyssS2BuffType.None;
    public Dictionary<AbyssS2Buff, int> buffs = new();
    public HashSet<string> purchasedGoods = new();

    public void Reset()
    {
        arrivedLevel = 1;
        money = 0;
        favoriteType = AbyssS2BuffType.None;
        buffs.Clear();
    }
}

public static class AbyssS2SaveManager
{
    private static AbyssS2SaveData? _current;

    public static AbyssS2SaveData Current
    {
        get
        {
            if (_current == null)
                Load();
            return _current!;
        }
    }

    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "abyss_s2_save.txt");

    public static void Load()
    {
        _current = new AbyssS2SaveData();
        try
        {
            if (!File.Exists(SavePath)) return;
            foreach (var raw in File.ReadAllLines(SavePath))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var parts = raw.Split('=', 2);
                if (parts.Length != 2) continue;
                string key = parts[0].Trim();
                string val = parts[1].Trim();

                if (key == "arrivedLevel" && int.TryParse(val, out var lvl))
                    _current.arrivedLevel = Math.Clamp(lvl, 1, 30);
                else if (key == "money" && int.TryParse(val, out var m))
                    _current.money = Math.Max(0, m);
                else if (key == "favoriteType" && int.TryParse(val, out var ft))
                    _current.favoriteType = (AbyssS2BuffType)ft;
                else if (key == "goods")
                {
                    if (!string.IsNullOrEmpty(val))
                        _current.purchasedGoods.Add(val);
                }
                else if (key.StartsWith("buff_", StringComparison.Ordinal)
                    && int.TryParse(key.Substring(5), out var bid)
                    && int.TryParse(val, out var count)
                    && count > 0)
                {
                    _current.buffs[(AbyssS2Buff)bid] = count;
                }
            }
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to load Abyss S2 save: {ex}");
        }
    }

    public static void Save()
    {
        try
        {
            var d = Current;
            var sb = new StringBuilder();
            sb.AppendLine($"arrivedLevel={d.arrivedLevel}");
            sb.AppendLine($"money={d.money}");
            sb.AppendLine($"favoriteType={(int)d.favoriteType}");
            foreach (var g in d.purchasedGoods)
                sb.AppendLine($"goods={g}");
            foreach (var kv in d.buffs)
            {
                if (kv.Value > 0)
                    sb.AppendLine($"buff_{(int)kv.Key}={kv.Value}");
            }
            File.WriteAllText(SavePath, sb.ToString());
        }
        catch (Exception ex)
        {
            Core.LogError($"Failed to save Abyss S2 save: {ex}");
        }
    }
}
