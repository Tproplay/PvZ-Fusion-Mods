using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BringBackAbyss.Season2;

public enum AbyssS2BuffType
{
    None = 0,
    Survival = 1,
    Cold = 2,
    Flame = 3,
    Hypno = 4,
    Universal = 5,
    Poison = 6
}

public enum AbyssS2Buff
{
    生存_聚塑 = 0,
    生存_启命 = 1,
    生存_坚定 = 2,
    生存_弥合 = 3,
    生存_警戒 = 4,
    生存_霸体 = 5,
    生存_共存 = 6,
    生存_护盾 = 7,
    生存_治疗 = 8,
    生存_主宰 = 9,
    寒冰_聚塑 = 10,
    寒冰_刺骨 = 11,
    寒冰_凛风 = 12,
    寒冰_冻结 = 13,
    寒冰_保护 = 14,
    寒冰_折磨 = 15,
    寒冰_扩散 = 16,
    寒冰_凝神 = 17,
    寒冰_破冰 = 18,
    寒冰_永冻 = 19,
    魅惑_聚塑 = 20,
    魅惑_感应 = 21,
    魅惑_催眠 = 22,
    魅惑_无畏 = 23,
    魅惑_脆弱 = 24,
    魅惑_黑曜 = 25,
    魅惑_转世 = 26,
    魅惑_支援 = 27,
    魅惑_沉重 = 28,
    魅惑_共鸣 = 29,
    烈焰_聚塑 = 30,
    烈焰_爆破 = 31,
    烈焰_怒火 = 32,
    烈焰_红唇 = 33,
    烈焰_融化 = 34,
    烈焰_燃烧 = 35,
    烈焰_浴火 = 36,
    烈焰_鬼火 = 37,
    烈焰_诅咒 = 38,
    烈焰_太阳 = 39,
    通用_断水 = 40,
    通用_千斤 = 41,
    通用_急迫 = 42,
    通用_折扣 = 43,
    通用_密植 = 44,
    通用_超级 = 45,
    通用_究极 = 46,
    通用_极速 = 47,
    通用_强力 = 48,
    通用_专注 = 49,
    通用_迸发 = 50,
    通用_投资 = 51,
    通用_机遇 = 52,
    通用_命运 = 53,
    通用_时停 = 54,
    通用_升级 = 55,
    蒜毒_聚塑 = 56,
    蒜毒_腐蚀 = 57,
    蒜毒_侵蚀 = 58,
    蒜毒_血清 = 59,
    蒜毒_混乱 = 60,
    蒜毒_虚弱 = 61,
    蒜毒_反胃 = 62,
    蒜毒_虫噬 = 63,
    蒜毒_百毒 = 64,
    蒜毒_爆裂 = 65
}

public enum AbyssS2EnvironmentType
{
    MoreZombies = 0,
    FastAppear = 1,
    FastZombie = 2,
    StrongDefence = 3,
    ZombieMoreHealth = 4,
    ZombieMoreDamage = 5,
    ZombieStar = 6,
    PlantInjury = 7,
    ZombieRecover = 8,
    ZombieSplit = 9
}

public enum AbyssS2HardMode
{
    Default = 0,
    Hard = 1,
    Extreme = 2
}

public sealed class AbyssS2BuffInfo
{
    public string Name { get; set; } = string.Empty;
    public string Introduce { get; set; } = string.Empty;
    public float Value { get; set; }

    public string GetFormattedIntroduce()
    {
        return Introduce.Replace("{value}", Value.ToString(CultureInfo.InvariantCulture));
    }
}

public static class AbyssS2BuffDatabase
{
    private static bool _loaded;
    private static readonly Dictionary<AbyssS2Buff, AbyssS2BuffInfo> _infos = new();

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        string? json = AbyssS2AssetLoader.LoadText("AbyssBuffData");
        if (string.IsNullOrEmpty(json)) return;

        var matches = Regex.Matches(json, "\"name\"\\s*:\\s*\"([^\"]+)\"\\s*,\\s*\"introduce\"\\s*:\\s*\"([^\"]*)\"\\s*,\\s*\"value\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)");
        foreach (Match m in matches)
        {
            string rawName = m.Groups[1].Value;
            string intro = m.Groups[2].Value;
            float val = float.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0f;

            if (Enum.TryParse<AbyssS2Buff>(rawName, out var buff))
            {
                _infos[buff] = new AbyssS2BuffInfo
                {
                    Name = rawName,
                    Introduce = intro,
                    Value = val
                };
            }
        }
        Core.LogInfo($"Loaded {_infos.Count} Abyss S2 buffs from AbyssBuffData.json.");
    }

    public static AbyssS2BuffInfo GetInfo(AbyssS2Buff buff)
    {
        EnsureLoaded();
        if (_infos.TryGetValue(buff, out var info))
            return info;
        return new AbyssS2BuffInfo { Name = buff.ToString(), Introduce = buff.ToString(), Value = 0f };
    }

    public static float GetValue(AbyssS2Buff buff) => GetInfo(buff).Value;

    public static AbyssS2BuffType GetBuffType(AbyssS2Buff buff)
    {
        int id = (int)buff;
        if (id >= 0 && id <= 9) return AbyssS2BuffType.Survival;
        if (id >= 10 && id <= 19) return AbyssS2BuffType.Cold;
        if (id >= 20 && id <= 29) return AbyssS2BuffType.Hypno;
        if (id >= 30 && id <= 39) return AbyssS2BuffType.Flame;
        if (id >= 40 && id <= 55) return AbyssS2BuffType.Universal;
        if (id >= 56 && id <= 65) return AbyssS2BuffType.Poison;
        return AbyssS2BuffType.None;
    }

    public static string GetTypeName(AbyssS2BuffType type, bool isEnglish)
    {
        return type switch
        {
            AbyssS2BuffType.Survival => isEnglish ? "Survival" : "生存",
            AbyssS2BuffType.Cold => isEnglish ? "Ice" : "寒冰",
            AbyssS2BuffType.Flame => isEnglish ? "Flame" : "烈焰",
            AbyssS2BuffType.Hypno => isEnglish ? "Hypno" : "魅惑",
            AbyssS2BuffType.Universal => isEnglish ? "Universal" : "通用",
            AbyssS2BuffType.Poison => isEnglish ? "Poison" : "蒜毒",
            _ => isEnglish ? "None" : "无"
        };
    }

    public static string GetEnvironmentName(AbyssS2EnvironmentType env, bool isEnglish)
    {
        return env switch
        {
            AbyssS2EnvironmentType.MoreZombies => isEnglish ? "More Zombies" : "更多僵尸",
            AbyssS2EnvironmentType.FastAppear => isEnglish ? "Fast Spawns" : "出怪加速",
            AbyssS2EnvironmentType.FastZombie => isEnglish ? "Fast Zombies" : "僵尸加速",
            AbyssS2EnvironmentType.StrongDefence => isEnglish ? "Damage Reduction" : "强力减伤",
            AbyssS2EnvironmentType.ZombieMoreHealth => isEnglish ? "Bonus Zombie HP" : "僵尸加血",
            AbyssS2EnvironmentType.ZombieMoreDamage => isEnglish ? "Bonus Zombie DMG" : "僵尸加攻",
            AbyssS2EnvironmentType.ZombieStar => isEnglish ? "Zombie Meteor" : "僵尸陨星",
            AbyssS2EnvironmentType.PlantInjury => isEnglish ? "Plant Wounds" : "植物重伤",
            AbyssS2EnvironmentType.ZombieRecover => isEnglish ? "Zombie Regen" : "僵尸回血",
            AbyssS2EnvironmentType.ZombieSplit => isEnglish ? "Zombie Split" : "僵尸分裂",
            _ => env.ToString()
        };
    }
}
