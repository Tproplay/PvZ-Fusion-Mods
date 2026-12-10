using HarmonyLib;

namespace BringBackAbyss;

public static class ModInfo
{
    public const string ModName = "BringBackAbyss";
    public const string Version = "1.0.0";
    public const string Developer = "Tproplay";
    public const string HarmonyId = "com.tproplay.bringbackabyss";
}

public class Core
{
    public static Core? Instance { get; private set; }

    private HarmonyLib.Harmony? _harmony;

    public static void Initialize()
    {
        if (Instance != null)
            return;

        Instance = new Core();
        Instance.OnInitialize();
    }

    private void OnInitialize()
    {
        _ = Systems.AbyssManager.Instance;
        UI.AbyssUIRegistry.RegisterAll();
        _harmony = new HarmonyLib.Harmony(ModInfo.HarmonyId);
        _harmony.PatchAll();
    }

    public void OnUpdate()
    {
    }

    public void OnGUI()
    {
    }

    public void OnApplicationQuit()
    {
        Data.AbyssSaveManager.Save();
    }

    public static void LogInfo(string msg)
    {
#if MELONLOADER
        MelonLoader.MelonLogger.Msg(msg);
#elif BEPINEX
        BepInExEntry.Logger?.LogInfo(msg);
#endif
    }

    public static void LogWarning(string msg)
    {
#if MELONLOADER
        MelonLoader.MelonLogger.Warning(msg);
#elif BEPINEX
        BepInExEntry.Logger?.LogWarning(msg);
#endif
    }

    public static void LogError(string msg)
    {
#if MELONLOADER
        MelonLoader.MelonLogger.Error(msg);
#elif BEPINEX
        BepInExEntry.Logger?.LogError(msg);
#endif
    }
}
