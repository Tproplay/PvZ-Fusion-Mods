using System.Collections.Generic;
using BringBackAbyss.Systems;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.UI;

public static class AbyssUIRegistry
{
    private static bool _registered;
    private static readonly Stack<GameObject> _menuStack = new();
    private static bool _mainMenuWasDestroyed;
    private static GameObject? _cachedDevelopMenu;
    private static TMP_FontAsset? _cachedFont;
    private static TMP_FontAsset? _cachedEnglishFont;

    public static Transform? FindDeep(Transform? root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    public static void BindDeep(Transform root, string name, System.Action onClick, string? enLabel = null, string? zhLabel = null, bool playHoverSound = true, int clickSoundId = 29)
    {
        var t = FindDeep(root, name);
        if (t == null) return;

        var img = t.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;

        var uiBtn = t.GetComponent<UIButton>();
        if (uiBtn != null) UnityEngine.Object.Destroy(uiBtn);

        foreach (var col in t.GetComponents<Collider2D>())
        {
            if (col != null) UnityEngine.Object.Destroy(col);
        }

        foreach (var g in t.GetComponentsInChildren<Graphic>(true))
        {
            if (g != null && g.gameObject != t.gameObject)
                g.raycastTarget = false;
        }

        var btn = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        btn.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f),
            pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f),
            selectedColor = Color.white,
            disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
        btn.interactable = true;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(onClick);

        var trigger = t.GetComponent<UnityEngine.EventSystems.EventTrigger>() ?? t.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        trigger.triggers.Clear();

        if (clickSoundId >= 0)
        {
            var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
            };
            int sfx = clickSoundId;
            downEntry.callback.AddListener((System.Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                GameAPP.PlaySound(sfx, 0.5f, 1f);
            }));
            trigger.triggers.Add(downEntry);
        }

        if (playHoverSound)
        {
            var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
            };
            enterEntry.callback.AddListener((System.Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                GameAPP.PlaySound(27, 0.5f, 1f);
            }));
            trigger.triggers.Add(enterEntry);
        }

        if (enLabel != null && zhLabel != null)
            Data.AbyssLocalization.SetAllTexts(t, Data.AbyssLocalization.T(enLabel, zhLabel));
    }

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        ClassInjector.RegisterTypeInIl2Cpp<AbyssSeasonMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssMenu2>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssBagMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssStoreMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssDevelopMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssSelectDifficultyMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssSettlementMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssCheckInBag>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssCheckResetMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssCheckSellMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssHelpMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssBuffButton>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssBuffIcon>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssDevelopCard>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssGoods>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssLevelEnter>();
        ClassInjector.RegisterTypeInIl2Cpp<Patches.OldAbyssEnterButton>();
    }

    public static TMP_FontAsset? GetGameFont()
    {
        if (BringBackAbyss.Data.AbyssLocalization.IsEnglish)
        {
            if (_cachedEnglishFont == null)
                _cachedEnglishFont = BringBackAbyss.Season2.AbyssS2AssetLoader.LoadFont("English SDF");
            if (_cachedEnglishFont != null)
                return _cachedEnglishFont;
        }

        if (_cachedFont != null) return _cachedFont;

        if (GameAPP.canvas != null)
        {
            var existing = GameAPP.canvas.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existing != null && existing.font != null)
            {
                _cachedFont = existing.font;
                return _cachedFont;
            }
        }

        var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        if (fonts != null && fonts.Length > 0)
            _cachedFont = fonts[0];

        return _cachedFont;
    }

    public static void ApplyGameFont(GameObject root)
    {
        if (root == null) return;

        var font = GetGameFont();
        if (font != null)
        {
            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.font = font;
                if (font.material != null)
                {
                    tmp.fontSharedMaterial = font.material;
                    tmp.fontMaterial = font.material;
                }
                tmp.havePropertiesChanged = true;
                tmp.SetAllDirty();
            }
        }

        var legacyTexts = root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
        if (legacyTexts != null && legacyTexts.Length > 0)
        {
            Font? legacyFont = font != null ? font.sourceFontFile : null;
            if (legacyFont == null && GameAPP.canvas != null)
                legacyFont = GameAPP.canvas.GetComponentInChildren<UnityEngine.UI.Text>(true)?.font;
            if (legacyFont == null)
            {
                foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                {
                    if (f != null && f.name.IndexOf("Briannetod", System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        legacyFont = f;
                        break;
                    }
                }
            }
            if (legacyFont != null)
            {
                foreach (var lt in legacyTexts)
                {
                    if (lt != null) lt.font = legacyFont;
                }
            }
        }
    }

    private static void SetMainMenuBlocked(bool blocked)
    {
        if (blocked)
        {
            if (!_mainMenuWasDestroyed)
            {
                bool hadMainMenu = GameObject.Find("MainMenu(Clone)") != null
                    || UnityEngine.Object.FindObjectOfType<MainMenu>() != null;

                if (hadMainMenu)
                {
                    GameAPP.UIManager?.PopAll();

                    var leftover = GameObject.Find("MainMenu(Clone)");
                    if (leftover == null)
                    {
                        var mainMenu = UnityEngine.Object.FindObjectOfType<MainMenu>();
                        if (mainMenu != null) leftover = mainMenu.gameObject;
                    }
                    if (leftover != null)
                        UnityEngine.Object.Destroy(leftover);

                    _mainMenuWasDestroyed = true;
                }
            }
        }
        else if (_mainMenuWasDestroyed)
        {
            _mainMenuWasDestroyed = false;
            UIMgr.EnterMainMenu();
            if (GameObject.Find("MainMenu(Clone)") == null && UnityEngine.Object.FindObjectOfType<MainMenu>() == null)
                GameAPP.UIManager?.Push(UIType.MainMenu);
        }
    }

    public static GameObject? OpenMenu(string prefabName)
    {
        RegisterAll();

        foreach (var existing in _menuStack)
        {
            if (existing != null && (existing.name == prefabName || existing.name == prefabName + "(Clone)"))
            {
                existing.transform.SetAsLastSibling();
                return existing;
            }
        }

        if (_menuStack.Count == 0)
            SetMainMenuBlocked(true);

        Transform? parent = GameAPP.canvas != null ? GameAPP.canvas.transform : null;
        GameObject? go;

        if (prefabName == "AbyssSeasonMenu")
        {
            go = InstantiateSeasonMenu(parent);
            if (go == null) return null;
            go.transform.SetAsLastSibling();
            var seasonMenu = go.GetComponent<AbyssSeasonMenu>() ?? go.AddComponent<AbyssSeasonMenu>();
            seasonMenu.Initialize();
            _menuStack.Push(go);
            return go;
        }

        if (prefabName == "AbyssMenu" && _menuStack.Count > 0)
        {
            var prev = _menuStack.Peek();
            if (prev != null && prev.GetComponent<AbyssSeasonMenu>() != null)
                prev.SetActive(false);
        }

        if (prefabName == "AbyssDevelopMenu" && _cachedDevelopMenu != null)
        {
            go = _cachedDevelopMenu;
            if (parent != null && go.transform.parent != parent)
                go.transform.SetParent(parent, false);
            go.SetActive(true);
            go.transform.SetAsLastSibling();
            _menuStack.Push(go);
            return go;
        }

        go = AbyssAssetLoader.InstantiateUI(prefabName, parent);
        if (go == null) return null;

        if (prefabName == "AbyssDevelopMenu")
            _cachedDevelopMenu = go;

        go.transform.SetAsLastSibling();

        foreach (var img in go.GetComponentsInChildren<Image>(true))
        {
            if (img != null && img.material != null && img.material.shader != null &&
                img.material.shader.name.Contains("Error", StringComparison.OrdinalIgnoreCase))
            {
                img.material = null;
            }
        }

        BringBackAbyss.Data.AbyssLocalization.TranslateMenuTexts(go);
        AttachComponentForPrefab(go, prefabName);
        ApplyGameFont(go);
        _menuStack.Push(go);
        return go;
    }

    public static void CloseTopMenu()
    {
        while (_menuStack.Count > 0)
        {
            var top = _menuStack.Pop();
            if (top != null)
            {
                if (top == _cachedDevelopMenu)
                    top.SetActive(false);
                else
                    UnityEngine.Object.Destroy(top);
                break;
            }
        }

        if (_menuStack.Count == 0)
        {
            SetMainMenuBlocked(false);
        }
        else
        {
            var nextTop = _menuStack.Peek();
            if (nextTop != null && !nextTop.activeSelf)
            {
                nextTop.SetActive(true);
                nextTop.transform.SetAsLastSibling();
            }
        }
    }

    private static GameObject? InstantiateSeasonMenu(Transform? parent)
    {
        GameObject? template = Resources.Load<GameObject>("ui/prefabs/ChallengeMenu");
        if (template == null && GameAPP.UIManager != null)
        {
            if (GameAPP.UIManager.UIPrefabs != null && GameAPP.UIManager.UIPrefabs.ContainsKey(UIType.ChallengeMenu))
                template = GameAPP.UIManager.UIPrefabs[UIType.ChallengeMenu];
        }
        if (template == null)
        {
            foreach (var obj in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (obj != null && obj.name == "ChallengeMenu")
                {
                    template = obj;
                    break;
                }
            }
        }

        if (template == null)
        {
            BringBackAbyss.Core.LogError("Could not find ChallengeMenu prefab for AbyssSeasonMenu.");
            return null;
        }

        var go = UnityEngine.Object.Instantiate(template, parent, false);
        go.name = "AbyssSeasonMenu";
        go.SetActive(true);

        foreach (var oldMenu in go.GetComponents<BaseMenu>())
        {
            if (oldMenu != null)
                UnityEngine.Object.DestroyImmediate(oldMenu);
        }

        foreach (var uiBtn in go.GetComponentsInChildren<UIButton>(true))
        {
            if (uiBtn != null)
                UnityEngine.Object.DestroyImmediate(uiBtn);
        }

        foreach (var col in go.GetComponentsInChildren<Collider2D>(true))
        {
            if (col != null)
                UnityEngine.Object.DestroyImmediate(col);
        }

        var oldAnim = go.GetComponent<Animator>();
        if (oldAnim != null)
            oldAnim.enabled = false;

        return go;
    }

    public static void CloseAll()
    {
        while (_menuStack.Count > 0)
        {
            var top = _menuStack.Pop();
            if (top != null)
            {
                if (top == _cachedDevelopMenu)
                    top.SetActive(false);
                else
                    UnityEngine.Object.Destroy(top);
            }
        }
        _mainMenuWasDestroyed = false;
    }

    private static void AttachComponentForPrefab(GameObject go, string prefabName)
    {
        switch (prefabName)
        {
            case "AbyssMenu":
                if (go.GetComponent<AbyssMenu>() == null) go.AddComponent<AbyssMenu>();
                break;
            case "AbyssMenu2":
                if (go.GetComponent<AbyssMenu2>() == null) go.AddComponent<AbyssMenu2>();
                break;
            case "AbyssBagMenu":
                if (go.GetComponent<AbyssBagMenu>() == null) go.AddComponent<AbyssBagMenu>();
                break;
            case "AbyssStoreMenu":
                if (go.GetComponent<AbyssStoreMenu>() == null) go.AddComponent<AbyssStoreMenu>();
                break;
            case "AbyssDevelopMenu":
                if (go.GetComponent<AbyssDevelopMenu>() == null) go.AddComponent<AbyssDevelopMenu>();
                break;
            case "AbyssSelectDifficulty":
                if (go.GetComponent<AbyssSelectDifficultyMenu>() == null) go.AddComponent<AbyssSelectDifficultyMenu>();
                break;
            case "AbyssSettlementMenu":
                if (go.GetComponent<AbyssSettlementMenu>() == null) go.AddComponent<AbyssSettlementMenu>();
                break;
            case "AbyssCheckInBag":
                if (go.GetComponent<AbyssCheckInBag>() == null) go.AddComponent<AbyssCheckInBag>();
                break;
            case "AbyssCheckReset":
                if (go.GetComponent<AbyssCheckResetMenu>() == null) go.AddComponent<AbyssCheckResetMenu>();
                break;
            case "AbyssCheckSellBuff":
                if (go.GetComponent<AbyssCheckSellMenu>() == null) go.AddComponent<AbyssCheckSellMenu>();
                break;
            case "AbyssHelpMenu":
                if (go.GetComponent<AbyssHelpMenu>() == null) go.AddComponent<AbyssHelpMenu>();
                break;
        }
    }
}
