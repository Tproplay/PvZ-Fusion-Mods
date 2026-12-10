#if MELONLOADER
using MelonLoader;

[assembly: MelonInfo(typeof(BringBackAbyss.MelonLoaderEntry), BringBackAbyss.ModInfo.ModName, BringBackAbyss.ModInfo.Version, BringBackAbyss.ModInfo.Developer)]
[assembly: MelonGame("LanPiaoPiao", "PlantsVsZombiesRH")]
[assembly: HarmonyDontPatchAll]

namespace BringBackAbyss;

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
