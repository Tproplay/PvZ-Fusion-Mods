using System;
using System.Collections.Generic;
using BringBackAchievements.Data;
using BringBackAchievements.Systems;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BringBackAchievements.UI;

public static class AchievementUIRegistry
{
    private static bool _registered;
    private static TMP_FontAsset? _cachedGameFont;
    private static TMP_FontAsset? _cachedEnglishFont;
    private static GameObject? _activeMenuObj;
    private static bool _mainMenuWasDestroyed;

    public static bool IsMenuOpen => _activeMenuObj != null && _activeMenuObj.activeSelf;

    public static void RefreshMenuIfOpen()
    {
        if (_activeMenuObj != null && _activeMenuObj.activeSelf)
        {
            _activeMenuObj.GetComponent<AchievementMenu>()?.RefreshAllClips();
        }
    }

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        TryRegister<AchievementMenu>();
        TryRegister<AchievementClip>();
        TryRegister<AchievementText>();
        TryRegister<Patches.MainMenuNameboardAnimator>();
    }

    private static void TryRegister<T>() where T : MonoBehaviour
    {
        try
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<T>())
                ClassInjector.RegisterTypeInIl2Cpp<T>();
        }
        catch (Exception ex)
        {
            Core.LogWarning($"RegisterTypeInIl2Cpp<{typeof(T).Name}>: {ex.Message}");
        }
    }

    public static TMP_FontAsset? GetGameFont()
    {
        if (_cachedGameFont != null) return _cachedGameFont;

        try
        {
            var allFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (allFonts != null)
            {
                foreach (var f in allFonts)
                {
                    if (f == null || string.IsNullOrEmpty(f.name)) continue;
                    if (!f.name.Contains("Briannetod", StringComparison.OrdinalIgnoreCase) &&
                        !f.name.Contains("Liberation", StringComparison.OrdinalIgnoreCase) &&
                        f.sourceFontFile != null)
                    {
                        _cachedGameFont = f;
                        return _cachedGameFont;
                    }
                }
            }

            foreach (var t in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            {
                if (t != null && t.font != null &&
                    !t.font.name.Contains("Briannetod", StringComparison.OrdinalIgnoreCase))
                {
                    _cachedGameFont = t.font;
                    return _cachedGameFont;
                }
            }
        }
        catch { }

        return null;
    }

    public static TMP_FontAsset? GetEnglishFont()
    {
        if (_cachedEnglishFont != null) return _cachedEnglishFont;

        try
        {
            var allFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (allFonts != null)
            {
                foreach (var f in allFonts)
                {
                    if (f == null || string.IsNullOrEmpty(f.name)) continue;
                    if (f.name.Contains("English", StringComparison.OrdinalIgnoreCase))
                    {
                        _cachedEnglishFont = f;
                        return _cachedEnglishFont;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Core.LogWarning($"GetEnglishFont fallback to game font: {ex.Message}");
        }

        return GetGameFont();
    }

    public static void ApplyGameFont(GameObject root)
    {
        var font = AchievementLocalization.IsEnglish ? GetEnglishFont() : GetGameFont();
        if (font == null) return;

        foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp != null) tmp.font = font;
        }
        foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp != null) tmp.font = font;
        }

        var unityFont = font.sourceFontFile;
        if (unityFont != null)
        {
            foreach (var txt in root.GetComponentsInChildren<Text>(true))
            {
                if (txt == null) continue;
                txt.font = unityFont;
            }
        }
    }

    public static GameObject? OpenMenu()
    {
        RegisterAll();

        SetMainMenuBlocked(true);

        try { GameAPP.Instance?.PlayMusic(MusicType.SelectCard); } catch { }

        if (_activeMenuObj != null)
        {
            _activeMenuObj.SetActive(true);
            var existing = _activeMenuObj.GetComponent<AchievementMenu>();
            existing?.RefreshAllClips();
            return _activeMenuObj;
        }

        var prefab = AchievementAssetLoader.LoadPrefab("AchievementMenu");
        if (prefab == null)
        {
            Core.LogError("AchievementMenu prefab could not be loaded from achievement_ui.bundle.");
            return null;
        }

        var parent = GameAPP.canvas != null ? GameAPP.canvas.transform : null;
        var logger = Debug.unityLogger.TryCast<UnityEngine.Logger>();
        bool prevLog = logger?.logEnabled ?? true;
        if (logger != null) logger.logEnabled = false;
        GameObject go;
        try
        {
            go = UnityEngine.Object.Instantiate(prefab, parent);
        }
        finally
        {
            if (logger != null) logger.logEnabled = prevLog;
        }
        go.name = "AchievementMenu";

        ApplyGameFont(go);
        var menu = go.AddComponent<AchievementMenu>();
        _activeMenuObj = go;
        return go;
    }

    public static void CloseMenu()
    {
        if (_activeMenuObj != null)
        {
            _activeMenuObj.SetActive(false);
        }

        SetMainMenuBlocked(false);
    }

    private static void SetMainMenuBlocked(bool blocked)
    {
        if (blocked)
        {
            if (_mainMenuWasDestroyed) return;

            var activeMainMenu = FindActiveMainMenu();
            if (activeMainMenu != null)
                AchievementLocalization.DetectLanguage(activeMainMenu);

            var leftover = activeMainMenu ?? GameObject.Find("MainMenu(Clone)");
            if (leftover == null) return;

            // Pop through UIResourcesLoader first so menuStack doesn't hold a destroyed MainMenu
            try { GameAPP.UIManager?.PopAll(); } catch { }

            leftover = GameObject.Find("MainMenu(Clone)") ?? FindActiveMainMenu();
            if (leftover != null)
                UnityEngine.Object.Destroy(leftover);

            _mainMenuWasDestroyed = true;
        }
        else if (_mainMenuWasDestroyed)
        {
            _mainMenuWasDestroyed = false;
            try { UIMgr.EnterMainMenu(); } catch { }

            if (GameObject.Find("MainMenu(Clone)") == null && UnityEngine.Object.FindObjectOfType<MainMenu>() == null)
            {
                try { GameAPP.UIManager?.Push(UIType.MainMenu); } catch { }
            }
        }
        else
        {
            try { GameAPP.Instance?.PlayMusic(MusicType.MainMenu); } catch { }
        }
    }

    private static GameObject? FindActiveMainMenu()
    {
        var mainMenus = Resources.FindObjectsOfTypeAll<MainMenu>();
        if (mainMenus != null)
        {
            foreach (var mm in mainMenus)
            {
                if (mm != null && mm.gameObject.activeInHierarchy)
                    return mm.gameObject;
            }
        }
        return null;
    }

    public static Transform? FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    public static void BindButton(Transform root, string childName, Action onClick, bool playHoverSound = false, int clickSoundId = 29)
    {
        var t = FindDeep(root, childName);
        if (t == null)
        {
            Core.LogWarning($"BindButton: '{childName}' not found under '{root.name}'");
            return;
        }
        BindButton(t, onClick, playHoverSound, clickSoundId);
    }

    public static void BindButton(Transform t, Action onClick, bool playHoverSound = false, int clickSoundId = 29)
    {
        var uiBtn = t.GetComponent<UIButton>();
        if (uiBtn != null) UnityEngine.Object.Destroy(uiBtn);

        var col = t.GetComponent<Collider2D>();
        if (col != null) UnityEngine.Object.Destroy(col);

        var img = t.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;

        var btn = t.GetComponent<Button>();
        if (btn == null) btn = t.gameObject.AddComponent<Button>();

        btn.transition = Selectable.Transition.ColorTint;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener((UnityEngine.Events.UnityAction)onClick);

        var trigger = t.GetComponent<EventTrigger>() ?? t.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        if (playHoverSound)
        {
            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ =>
            {
                try { GameAPP.PlaySound(27, 0.5f, 1f); } catch { }
            }));
            trigger.triggers.Add(enterEntry);
        }

        var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        downEntry.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ =>
        {
            try { GameAPP.PlaySound(clickSoundId, 0.5f, 1f); } catch { }
        }));
        trigger.triggers.Add(downEntry);
    }

    public static void SetAllTexts(Transform? root, string text)
    {
        if (root == null) return;
        foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp != null) tmp.text = text;
        }
        foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp != null) tmp.text = text;
        }
        foreach (var txt in root.GetComponentsInChildren<Text>(true))
        {
            if (txt != null) txt.text = text;
        }
    }
}
