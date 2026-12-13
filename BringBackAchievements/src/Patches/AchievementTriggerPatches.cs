using BringBackAchievements.Systems;
using HarmonyLib;

namespace BringBackAchievements.Patches;

[HarmonyPatch(typeof(Board), nameof(Board.Start))]
public static class BoardStartAchievementPatch
{
    private static void Postfix()
    {
        AchievementManager.NotifyBoardStart(GameAPP.theBoardType);
    }
}

[HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.SetPlant))]
public static class CreatePlantAchievementPatch
{
    private static void Postfix(Plant? __result)
    {
        if (__result == null) return;
        AchievementManager.NotifyPlantCreated(__result.thePlantType);
    }
}
