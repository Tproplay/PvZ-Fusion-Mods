using System;
using System.Collections.Generic;
using BringBackAchievements.Data;
using BringBackAchievements.Systems;
using HarmonyLib;
using UnityEngine;

namespace BringBackAchievements.Patches;

internal static class AchievementMatchTracker
{
    public static readonly Dictionary<int, int> BigWallNutDamageToZombie = new();
    public static readonly Dictionary<int, float> UltimateGargantuarSpawnTime = new();
    public static int TotalSunSpentInMatch;
    public static bool UsedWallNutInMatch;
    public static float MatchStartRealtime;

    public static void Reset()
    {
        BigWallNutDamageToZombie.Clear();
        UltimateGargantuarSpawnTime.Clear();
        TotalSunSpentInMatch = 0;
        UsedWallNutInMatch = false;
        MatchStartRealtime = Time.realtimeSinceStartup;
    }
}

[HarmonyPatch(typeof(Board), nameof(Board.Start))]
public static class BoardStartAchievementPatch
{
    private static void Postfix()
    {
        AchievementMatchTracker.Reset();
        if (GameAPP.theBoardType == LevelType.TravelAdvanture)
            AchievementManager.UnlockAchievement(Achievement.WelcomeChallenge);
    }
}

[HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
public static class CreatePlantAchievementPatch
{
    private static readonly Dictionary<PlantType, Achievement> PlantDiscoverMap = new()
    {
        { PlantType.PeaSunFlower, Achievement.PeaSunflower },
        { PlantType.GatlingPea, Achievement.GatlingPea },
        { PlantType.TwinFlower, Achievement.TwinFlower },
        { PlantType.SuperGatling, Achievement.SuperGatling },
        { PlantType.Squashkelp, Achievement.SquashKelp },
        { PlantType.ThreeSpike, Achievement.ThreeSpike },
        { PlantType.SeaSunShroom, Achievement.SunSeaShroom },
        { PlantType.StarBlover, Achievement.StarBlover },
        { PlantType.CornCabbage, Achievement.CornCabbage },
        { PlantType.CabbageUmbrella, Achievement.CabbageUmbrella },
        { PlantType.GoldMelon, Achievement.GoldMelon },
        { PlantType.SquashTorch, Achievement.SquashTorch },
        { PlantType.UltimateTorch, Achievement.UltimateTorch },
        { PlantType.SuperKelp, Achievement.Superkelp },
        { PlantType.DarkThreePeater, Achievement.DarkThreePeater },
        { PlantType.AshThreePeater, Achievement.AshThreePeater },
        { PlantType.SuperThreePeater, Achievement.SuperThreePeater },
        { PlantType.MagnetCactus, Achievement.MagnetCactus },
        { PlantType.SuperStar, Achievement.SuperStar },
        { PlantType.UltimateStar, Achievement.UltimateStar },
        { PlantType.SuperCherryShooter, Achievement.SuperCherryShooter },
        { PlantType.UltimateGatling, Achievement.UltimateGatling },
        { PlantType.HypnoEmperor, Achievement.HypnoEmperor },
        { PlantType.CobCannon, Achievement.CobCannon },
        { PlantType.IceCannon, Achievement.IceCannon },
        { PlantType.FireCannon, Achievement.FireCannon },
        { PlantType.UltimateCannon, Achievement.UltimateCannon },
        { PlantType.SuperUmbrella, Achievement.SuperUmbrella },
        { PlantType.EmeraldUmbrella, Achievement.EmeraldUmbrella },
        { PlantType.RedEmeraldUmbrella, Achievement.RedEmeraldUmbrella },
        { PlantType.SuperFume, Achievement.SuperFume },
        { PlantType.UltimateFume, Achievement.UltimateFume },
        { PlantType.UltimateGloom, Achievement.UltimteGloom },
        { PlantType.CattailPlant, Achievement.CattailPlant },
        { PlantType.CattailGirl, Achievement.CattailGirl },
        { PlantType.CattailLour, Achievement.Cattailour },
        { PlantType.SuperChomper, Achievement.SuperChomper },
        { PlantType.UltimateChomper, Achievement.UltimateChomper },
        { PlantType.UltimateTallNut, Achievement.UltimateTallNut },
        { PlantType.SuperSunNut, Achievement.SuperSunNut },
        { PlantType.UltimatePumpkin, Achievement.UltimatePumpkin },
        { PlantType.IronNut, Achievement.IronNut },
        { PlantType.ScaredyHypno, Achievement.ScaredyHypno },
        { PlantType.HypnoNut, Achievement.HypnoNut },
        { PlantType.BigWallNut, Achievement.BigWallNut },
    };

    private static void Postfix(Plant __result, PlantType theSeedType, Plant targetPlant)
    {
        if (__result == null) return;

        if (targetPlant != null)
            AchievementManager.UnlockAchievement(Achievement.Welcome);

        if (theSeedType == PlantType.WallNut || theSeedType == PlantType.TallNut || theSeedType == PlantType.BigWallNut)
            AchievementMatchTracker.UsedWallNutInMatch = true;

        if (targetPlant != null && theSeedType == PlantType.WallNut && targetPlant.thePlantType == PlantType.WallNut)
            AchievementManager.UnlockAchievement(Achievement.BigWallNut);

        if (PlantDiscoverMap.TryGetValue(theSeedType, out var ach))
            AchievementManager.UnlockAchievement(ach);

        if (Board.Instance != null && theSeedType == PlantType.ThreePeater &&
            (__result.thePlantRow == 0 || __result.thePlantRow == Board.Instance.rowNum - 1))
        {
            AchievementManager.UnlockAchievement(Achievement.ThreePeater);
        }
    }
}

[HarmonyPatch(typeof(Zombie), nameof(Zombie.Start))]
public static class ZombieStartAchievementPatch
{
    private static void Postfix(Zombie __instance)
    {
        if (__instance == null) return;

        if (__instance.theZombieType == ZombieType.JacksonZombie)
            AchievementManager.UnlockAchievement(Achievement.JacksonZombie);
        else if (__instance.theZombieType == ZombieType.CherryPaperZ95)
            AchievementManager.UnlockAchievement(Achievement.CherryPaper95);
        else if (__instance.theZombieType == ZombieType.UltimateGargantuar)
            AchievementMatchTracker.UltimateGargantuarSpawnTime[__instance.GetInstanceID()] = Time.time;
    }
}

[HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage))]
public static class ZombieTakeDamageAchievementPatch
{
    private static void Postfix(Zombie __instance)
    {
        if (__instance == null) return;

        if (__instance.isMindControlled)
            AchievementManager.UnlockAchievement(Achievement.HypnoShroom);

        if (__instance.theZombieType == ZombieType.UltimateGargantuar && __instance.theHealth <= 0)
        {
            int id = __instance.GetInstanceID();
            if (AchievementMatchTracker.UltimateGargantuarSpawnTime.TryGetValue(id, out float spawnT) &&
                Time.time - spawnT <= 10f)
            {
                AchievementManager.UnlockAchievement(Achievement.SuperDamage);
            }
        }
    }
}

[HarmonyPatch(typeof(Zombie), nameof(Zombie.SetPoison))]
public static class ZombieSetPoisonAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.GarlicCorn);
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.TakeDamage))]
public static class PlantTakeDamageAchievementPatch
{
    private static void Postfix(Plant __instance)
    {
        if (__instance == null) return;

        if (__instance.thePlantType == PlantType.WallNut)
            AchievementManager.UnlockAchievement(Achievement.WallNut);
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.PlantUpdate))]
public static class PlantUpdateAchievementPatch
{
    private static void Postfix(Plant __instance)
    {
        if (__instance == null) return;

        if (__instance.currentLightLevel > 10)
            AchievementManager.UnlockAchievement(Achievement.Plantern);

        if (__instance.thePlantType == PlantType.SuperMachineNut)
        {
            if (__instance.thePlantHealth > 1_000_000)
                AchievementManager.UnlockAchievement(Achievement.SuperMachineNut);
            if (__instance.thePlantHealth >= 100_000_000)
                AchievementManager.UnlockAchievement(Achievement.SuperMachineNut_health);
        }
    }
}

[HarmonyPatch(typeof(Plant), nameof(Plant.UpdateMagnetCount))]
public static class PlantMagnetCountAchievementPatch
{
    private static void Postfix(int count)
    {
        if (count >= 2)
            AchievementManager.UnlockAchievement(Achievement.MagnetShroom);
        if (count >= 50)
            AchievementManager.UnlockAchievement(Achievement.MagnetShroom2);
    }
}

[HarmonyPatch(typeof(LilyPad), nameof(LilyPad.SummonUpdate))]
public static class LilyPadSummonAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.LilyPad);
    }
}

[HarmonyPatch(typeof(MoneyMelon), nameof(MoneyMelon.AnimSuperShoot))]
public static class MoneyMelonAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.GoldMelon);
    }
}

[HarmonyPatch(typeof(SuperUmbrella), nameof(SuperUmbrella.ConvertZombie))]
public static class SuperUmbrellaAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.SuperUmbrella);
    }
}

[HarmonyPatch(typeof(CabbageUmbrella), nameof(CabbageUmbrella.AdjustBulletSpeed))]
public static class CabbageUmbrellaAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.CabbageUmbrella);
    }
}

[HarmonyPatch(typeof(SuperSunNut), nameof(SuperSunNut.SummonAndRecover))]
public static class SuperSunNutAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.SuperSunNut);
    }
}

[HarmonyPatch(typeof(SunMagnetShroom), nameof(SunMagnetShroom.AnimProduce))]
public static class SunMagnetAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.SunMagnet);
    }
}

[HarmonyPatch(typeof(HypnoMagnet), nameof(HypnoMagnet.AnimSummon))]
public static class HypnoMagnetAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.HypnoMagnet);
    }
}

[HarmonyPatch(typeof(Bullet_ultimateStar), nameof(Bullet_ultimateStar.HitZombie))]
public static class UltimateStarDamageAchievementPatch
{
    private static void Postfix(Bullet_ultimateStar __instance)
    {
        if (__instance != null && __instance.Damage > 1800)
            AchievementManager.UnlockAchievement(Achievement.UltimateStar2);
    }
}

[HarmonyPatch(typeof(PrizeMgr), nameof(PrizeMgr.Clicked))]
public static class PrizeMgrClickedAchievementPatch
{
    private static void Postfix()
    {
        if (GameAPP.theBoardType != LevelType.TravelAdvanture) return;

        AchievementManager.UnlockAchievement(Achievement.Travel);
        if (!AchievementMatchTracker.UsedWallNutInMatch)
            AchievementManager.UnlockAchievement(Achievement.Travel_noNut);
        if (Time.realtimeSinceStartup - AchievementMatchTracker.MatchStartRealtime <= 40f * 60f)
            AchievementManager.UnlockAchievement(Achievement.Travel_fast);

        var data = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
        if (data != null &&
            (data.advBuffs == null || data.advBuffs.Count == 0) &&
            (data.ultiBuffs == null || data.ultiBuffs.Count == 0))
        {
            AchievementManager.UnlockAchievement(Achievement.Travel_noBuff);
        }

        int lvl = GameAPP.theBoardLevel;
        if (lvl == 2) AchievementManager.UnlockAchievement(Achievement.Travel2);
        if (lvl == 3) AchievementManager.UnlockAchievement(Achievement.Travel3);
    }
}

[HarmonyPatch(typeof(BombCherry), nameof(BombCherry.Explode), new[] { typeof(IDamageMaker) })]
public static class BombCherryExplodeAchievementPatch
{
    private static void Postfix(BombCherry __instance)
    {
        if (__instance == null) return;

        if (__instance.bulletFromZombie && __instance.killCount >= 4)
            AchievementManager.UnlockAchievement(Achievement.CherryPaper);

        if (!__instance.bulletFromZombie && __instance.bombType == CherryBombType.Sun && __instance.killCount >= 10)
            AchievementManager.UnlockAchievement(Achievement.SunBomb);
    }
}

[HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPuffTransform))]
public static class PuffSpreadAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.UnlockAchievement(Achievement.Puff);
    }
}

[HarmonyPatch(typeof(BigWallNut), nameof(BigWallNut.FixedUpdate))]
public static class BigWallNutAchievementPatch
{
    private static void Postfix(BigWallNut __instance)
    {
        if (__instance == null || __instance.damageZombies == null) return;

        if (__instance.damageZombies.Count >= 10)
            AchievementManager.UnlockAchievement(Achievement.BigWallNut2);
    }
}

[HarmonyPatch(typeof(BigWallNut), nameof(BigWallNut.Round))]
public static class BigWallNutRoundAchievementPatch
{
    private static void Postfix(BigWallNut __instance)
    {
        if (__instance == null || Board.Instance == null || Board.Instance.zombieArray == null) return;

        foreach (var z in Board.Instance.zombieArray)
        {
            if (z == null || z.theZombieRow != __instance.thePlantRow) continue;
            if (Mathf.Abs(z.transform.position.x - __instance.transform.position.x) > 1.5f) continue;

            int id = z.GetInstanceID();
            AchievementMatchTracker.BigWallNutDamageToZombie.TryGetValue(id, out int total);
            total += 1800;
            AchievementMatchTracker.BigWallNutDamageToZombie[id] = total;
            if (total >= 20_000)
                AchievementManager.UnlockAchievement(Achievement.BigWallNut3);
        }
    }
}

[HarmonyPatch(typeof(Bullet), nameof(Bullet.CheckPlant))]
public static class BulletCheckPlantAchievementPatch
{
    private static void Postfix(Bullet __instance, Plant plant)
    {
        if (__instance == null || plant == null) return;

        if ((plant.thePlantType == PlantType.CabbageUmbrella ||
             plant.thePlantType == PlantType.EmeraldUmbrella ||
             plant.thePlantType == PlantType.RedEmeraldUmbrella ||
             plant.thePlantType == PlantType.SuperUmbrella) &&
            __instance.theBulletType.ToString().Contains("Melon", StringComparison.OrdinalIgnoreCase))
        {
            AchievementManager.UnlockAchievement(Achievement.MelonJump);
        }
    }
}

[HarmonyPatch(typeof(Board), nameof(Board.UseSun))]
public static class BoardUseSunAchievementPatch
{
    private static void Postfix(float count)
    {
        if (GameAPP.theBoardType != LevelType.TravelAdvanture || count <= 0f) return;

        AchievementMatchTracker.TotalSunSpentInMatch += (int)count;
        if (AchievementMatchTracker.TotalSunSpentInMatch >= 1_000_000)
            AchievementManager.UnlockAchievement(Achievement.Travel_sun);
    }
}
