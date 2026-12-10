using System;
using System.Collections.Generic;

namespace BringBackAbyss.Data;

public enum AbyssHardMode
{
    Normal = 0,
    Hard = 1,
    Extreme = 2
}

public enum AbyssBuff
{
    强力打击 = 0,   // Power Strike: +25% Plant Damage (100)
    光合作用 = 1,   // Photosynthesis: +30% Max Health (50)
    精准打击 = 2,   // Precision Strike: +10% Crit Rate (200)
    致命暴击 = 3,   // Fatal Crit: +70% Crit Damage (200)
    极速连射 = 4,   // Rapid Fire: +25% Attack Speed (100)
    狂战士I = 5,    // Berserker I: +30% Damage per 10% missing HP (150)
    狂战士II = 6,   // Berserker II: +6% Damage Reduction per 10% missing HP (200)
    极速战备 = 7,   // Rapid Prep: +30% Glove Cooldown Speed (150)
    全息制冷 = 8,   // Holo Cooling: +30% Card Cooldown Speed (200)
    精打细算 = 9,   // Frugal: -10 Card Sun Cost (100)
    整装待发 = 10,  // Ready to Go: +150 Starting Sun (50)
    再生之力 = 11,  // Regeneration: Heal 300 HP every 15s (100)
    超级之力 = 12,  // Super Power: +5 Super Plant Limit (300)
    究极之力 = 13,  // Ultimate Power: +1 Ultimate Plant Limit (500)
    合理密植 = 14,  // Dense Planting: +10 Plant Limit (100)
    生命宝石 = 15,  // Life Gem: +0.3% Damage per 150 HP regen (300) -> 30% per 150 regen (0.3f * 15% etc.)
    速度宝石 = 16,  // Speed Gem: +15% Damage per 10% Attack Speed (300)
    力量宝石I = 17, // Power Gem I: +45% Damage per 10% Crit Rate (300)
    力量宝石II = 18,// Power Gem II: +25% Damage per 100% Crit Damage (300)
    合理投资 = 19,  // Smart Investment: +2 Refresh Count (Unique) (500)
    零元购 = 20,    // Zero-Cost Purchase: First plant costs 0 Sun (Unique) (100)
    锤锤乐 = 21,    // Hammer Time: +30% Hammer Cooldown Speed (100)
    无限火力 = 22,  // Infinite Firepower: Infinite attack speed, costs 1% Max HP per attack (Unique) (3000)
    残暴之力 = 23,  // Brutal Force: +10% Crit Rate, +70% Crit Damage (1000)
    生生不息 = 24,  // Endless Vitality: +30% Max HP, Heal 300 HP every 15s (1000)
    高级投资 = 25,  // Advanced Investment: +3 Refresh Count, +25% Attack Speed (Unique) (1000)
    力量宝石III = 26,// Power Gem III: +3% Crit Damage per 1% Crit Rate (2000)
    阳光宝石 = 27,  // Sun Gem: -5 Card Cost per 300 Extra Starting Sun (300)
    高级密植 = 28,  // Advanced Planting: +10 Plant Limit, +5 Super, +1 Ultimate (2000)
    高级战备 = 29   // Advanced Prep: +30% Glove Speed, +30% Hammer Speed (2000)
}

public static class AbyssBuffInfo
{
    public static readonly Dictionary<AbyssBuff, (string Description, int Cost)> Descriptions = new()
    {
        { AbyssBuff.强力打击, ("Plant attack damage +25%", 100) },
        { AbyssBuff.光合作用, ("Plant max HP +30%", 50) },
        { AbyssBuff.精准打击, ("Plant bullet crit rate +10%", 200) },
        { AbyssBuff.致命暴击, ("Plant bullet crit damage +70%", 200) },
        { AbyssBuff.极速连射, ("Plant attack speed +25%", 100) },
        { AbyssBuff.狂战士I, ("+30% damage per 10% missing HP", 150) },
        { AbyssBuff.狂战士II, ("+6% damage reduction per 10% missing HP", 200) },
        { AbyssBuff.极速战备, ("Glove cooldown speed +30%", 150) },
        { AbyssBuff.全息制冷, ("Card cooldown speed +30%", 200) },
        { AbyssBuff.精打细算, ("Card sun cost -10", 100) },
        { AbyssBuff.整装待发, ("Starting sun +150", 50) },
        { AbyssBuff.再生之力, ("Plants heal 300 HP every 15s", 100) },
        { AbyssBuff.超级之力, ("Super plant limit +5", 300) },
        { AbyssBuff.究极之力, ("Ultimate plant limit +1", 500) },
        { AbyssBuff.合理密植, ("Planting limit +10", 100) },
        { AbyssBuff.生命宝石, ("+30% damage per 150 HP regen", 300) },
        { AbyssBuff.速度宝石, ("+15% damage per 10% attack speed", 300) },
        { AbyssBuff.力量宝石I, ("+45% damage per 10% crit rate", 300) },
        { AbyssBuff.力量宝石II, ("+25% damage per 100% crit damage", 300) },
        { AbyssBuff.合理投资, ("Buff refresh count +2 (Unique)", 500) },
        { AbyssBuff.零元购, ("First plant placed costs 0 sun (Unique)", 100) },
        { AbyssBuff.锤锤乐, ("Hammer cooldown speed +30%", 100) },
        { AbyssBuff.无限火力, ("Shooters gain infinite attack speed, but lose 1% max HP per shot (Unique)", 3000) },
        { AbyssBuff.残暴之力, ("Crit rate +10%, crit damage +70%", 1000) },
        { AbyssBuff.生生不息, ("Max HP +30%, heal 300 HP every 15s", 1000) },
        { AbyssBuff.高级投资, ("Buff refresh count +3, attack speed +25% (Unique)", 1000) },
        { AbyssBuff.力量宝石III, ("+3% crit damage per 1% crit rate", 2000) },
        { AbyssBuff.阳光宝石, ("-5 card cost per 300 extra starting sun", 300) },
        { AbyssBuff.高级密植, ("Plant limit +10, Super +5, Ultimate +1", 2000) },
        { AbyssBuff.高级战备, ("Glove cooldown speed +30%, Hammer cooldown speed +30%", 2000) },
    };

    public static bool IsUnique(AbyssBuff buff) =>
        buff is AbyssBuff.合理投资 or AbyssBuff.零元购 or AbyssBuff.无限火力 or AbyssBuff.高级投资;
}
