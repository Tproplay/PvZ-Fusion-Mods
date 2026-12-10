using HarmonyLib;

namespace BringBackAchievements;

public static class ModInfo
{
    public const string ModName = "BringBackAchievements";
    public const string Version = "1.0.0";
    public const string Developer = "Tproplay";
    public const string HarmonyId = "com.tproplay.bringbackachievements";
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
        Systems.AchievementManager.Initialize();
        _harmony = new HarmonyLib.Harmony(ModInfo.HarmonyId);
        _harmony.PatchAll();
        LogInfo($"{ModInfo.ModName} v{ModInfo.Version} initialized.");
    }

    public void OnUpdate()
    {
    }

    public void OnGUI()
    {
    }

    public void OnApplicationQuit()
    {
        Data.AchievementSaveData.Save(Systems.AchievementManager.Achievements);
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
