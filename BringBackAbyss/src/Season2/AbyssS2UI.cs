using System.Collections.Generic;
using BringBackAbyss.Data;
using BringBackAbyss.UI;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace BringBackAbyss.Season2;

public static class AbyssS2UI
{
    private static bool _registered;
    private static readonly Stack<GameObject> _menuStack = new();

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2Menu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2BuffMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2SelectBuffMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2StoreMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2CheckResetMenu>();
        ClassInjector.RegisterTypeInIl2Cpp<AbyssS2HelpMenu>();
    }

    public static GameObject? OpenMenu(string prefabName)
    {
        RegisterAll();
        AbyssS2AssetLoader.EnsureLoaded();
        AbyssS2BuffDatabase.EnsureLoaded();

        foreach (var existing in _menuStack)
        {
            if (existing != null && (existing.name == prefabName || existing.name == prefabName + "(Clone)"))
            {
                existing.SetActive(true);
                existing.transform.SetAsLastSibling();
                return existing;
            }
        }

        Transform? parent = GameAPP.canvas != null ? GameAPP.canvas.transform : null;
        var go = AbyssS2AssetLoader.InstantiateUI(prefabName, parent);
        if (go == null) return null;

        // Strip any v3.4.2 BaseMenu/UIButton/Collider2D components from the cloned prefab
        foreach (var bm in go.GetComponents<BaseMenu>())
        {
            if (bm != null) UnityEngine.Object.DestroyImmediate(bm);
        }

        go.SetActive(true);
        go.transform.SetAsLastSibling();

        foreach (var img in go.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (img != null && img.material != null && img.material.shader != null &&
                img.material.shader.name.Contains("Error", System.StringComparison.OrdinalIgnoreCase))
            {
                img.material = null;
            }
        }

        AbyssLocalization.TranslateMenuTexts(go);
        AttachComponent(go, prefabName);
        AbyssUIRegistry.ApplyGameFont(go);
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
                UnityEngine.Object.Destroy(top);
                break;
            }
        }

        if (_menuStack.Count == 0 && AbyssSeasonMenu.Instance != null)
        {
            AbyssSeasonMenu.Instance.gameObject.SetActive(true);
            AbyssSeasonMenu.Instance.transform.SetAsLastSibling();
        }
    }

    public static void CloseAll()
    {
        while (_menuStack.Count > 0)
        {
            var top = _menuStack.Pop();
            if (top != null)
                UnityEngine.Object.Destroy(top);
        }
    }

    private static void AttachComponent(GameObject go, string prefabName)
    {
        switch (prefabName)
        {
            case "AbyssMenu":
                (go.GetComponent<AbyssS2Menu>() ?? go.AddComponent<AbyssS2Menu>()).Initialize();
                break;
            case "AbyssBuffMenu":
                (go.GetComponent<AbyssS2BuffMenu>() ?? go.AddComponent<AbyssS2BuffMenu>()).Initialize(false);
                break;
            case "AbyssBuffAlmanac":
                (go.GetComponent<AbyssS2BuffMenu>() ?? go.AddComponent<AbyssS2BuffMenu>()).Initialize(true);
                break;
            case "AbyssSelectBuffMenu":
                (go.GetComponent<AbyssS2SelectBuffMenu>() ?? go.AddComponent<AbyssS2SelectBuffMenu>()).Initialize();
                break;
            case "AbyssStoreMenu":
                (go.GetComponent<AbyssS2StoreMenu>() ?? go.AddComponent<AbyssS2StoreMenu>()).Initialize();
                break;
            case "AbyssCheckReset":
                (go.GetComponent<AbyssS2CheckResetMenu>() ?? go.AddComponent<AbyssS2CheckResetMenu>()).Initialize();
                break;
            case "AbyssHelpMenu":
                (go.GetComponent<AbyssS2HelpMenu>() ?? go.AddComponent<AbyssS2HelpMenu>()).Initialize();
                break;
        }
    }
}
