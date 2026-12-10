#if MELONLOADER
global using Il2Cpp;
global using Il2CppTMPro;
global using GameLevelMgr = Il2CppGameLevel.LevelManager;
global using GameLevelData = Il2CppGameLevel.LevelData;
global using GameBoardVictory = Il2CppGameLevel.BoardVictory;
#elif BEPINEX
global using TMPro;
global using GameLevelMgr = GameLevel.LevelManager;
global using GameLevelData = GameLevel.LevelData;
global using GameBoardVictory = GameLevel.BoardVictory;
#endif
