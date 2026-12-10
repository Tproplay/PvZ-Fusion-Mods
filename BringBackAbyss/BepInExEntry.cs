#if BEPINEX
using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace BringBackAbyss;

[BepInPlugin(ModInfo.HarmonyId, ModInfo.ModName, ModInfo.Version)]
public class BepInExEntry : BasePlugin
{
    internal static BepInEx.Logging.ManualLogSource? Logger;

    public override void Load()
    {
        Logger = Log;
        Core.Initialize();

        ClassInjector.RegisterTypeInIl2Cpp<BringBackAbyssUnityHook>();
        AddComponent<BringBackAbyssUnityHook>();
    }
}

public class BringBackAbyssUnityHook : MonoBehaviour
{
    public BringBackAbyssUnityHook(IntPtr ptr) : base(ptr) { }

#pragma warning disable CA1822 // Mark members as static
    private void Update() => Core.Instance?.OnUpdate();
    private void OnGUI() => Core.Instance?.OnGUI();
    private void OnApplicationQuit() => Core.Instance?.OnApplicationQuit();
#pragma warning restore CA1822 // Mark members as static
}
#endif
