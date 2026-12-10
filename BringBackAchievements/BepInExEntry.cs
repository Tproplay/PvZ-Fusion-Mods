#if BEPINEX
using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace BringBackAchievements;

[BepInPlugin(ModInfo.HarmonyId, ModInfo.ModName, ModInfo.Version)]
public class BepInExEntry : BasePlugin
{
    internal static BepInEx.Logging.ManualLogSource? Logger;

    public override void Load()
    {
        Logger = Log;
        Core.Initialize();

        ClassInjector.RegisterTypeInIl2Cpp<BringBackAchievementsUnityHook>();
        AddComponent<BringBackAchievementsUnityHook>();
    }
}

public class BringBackAchievementsUnityHook : MonoBehaviour
{
    public BringBackAchievementsUnityHook(IntPtr ptr) : base(ptr) { }

#pragma warning disable CA1822 // Mark members as static
    private void Update() => Core.Instance?.OnUpdate();
    private void OnGUI() => Core.Instance?.OnGUI();
    private void OnApplicationQuit() => Core.Instance?.OnApplicationQuit();
#pragma warning restore CA1822 // Mark members as static
}
#endif
