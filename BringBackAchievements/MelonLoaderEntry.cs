#if MELONLOADER
using MelonLoader;

[assembly: MelonInfo(typeof(BringBackAchievements.MelonLoaderEntry), BringBackAchievements.ModInfo.ModName, BringBackAchievements.ModInfo.Version, BringBackAchievements.ModInfo.Developer)]
[assembly: MelonGame("LanPiaoPiao", "PlantsVsZombiesRH")]
[assembly: HarmonyDontPatchAll]

namespace BringBackAchievements;

public class MelonLoaderEntry : MelonMod
{
    public override void OnInitializeMelon()
    {
        Core.Initialize();
    }

    public override void OnUpdate() => Core.Instance?.OnUpdate();
    public override void OnGUI() => Core.Instance?.OnGUI();
    public override void OnApplicationQuit() => Core.Instance?.OnApplicationQuit();
}
#endif
