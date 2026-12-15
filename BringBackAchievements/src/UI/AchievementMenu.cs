using System;
using System.Collections.Generic;
using BringBackAchievements.Data;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAchievements.UI;

public class AchievementMenu : MonoBehaviour
{
    public AchievementMenu(IntPtr ptr) : base(ptr) { }

    private readonly Dictionary<string, GameObject> _pages = new(StringComparer.OrdinalIgnoreCase);
    private Transform? _activePage;
    private readonly List<AchievementClip> _clips = new();

    private bool _isDragging;
    private Vector3 _lastMouseWorld;
    private const float DragSpeed = 1.0f;
    private const float MinScale = 0.25f;
    private const float MaxScale = 1.4f;

    private void Awake()
    {
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null) g.raycastTarget = false;
        }
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            if (col != null) Destroy(col);
        }

        var blockerImg = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        blockerImg.color = new Color(0f, 0f, 0f, 0f);
        blockerImg.raycastTarget = true;

        var bgTf = transform.Find("Background");
        if (bgTf != null)
        {
            var bgImg = bgTf.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = true;
        }

        var maskTf = AchievementUIRegistry.FindDeep(transform, "Mask");
        if (maskTf != null)
        {
            maskTf.gameObject.SetActive(true);
            var maskComp = maskTf.GetComponent<Mask>();
            if (maskComp != null) maskComp.enabled = true;
            var maskImg = maskTf.GetComponent<Image>();
            if (maskImg != null) maskImg.enabled = true;

            RegisterCategoryPages(maskTf);
        }

        AchievementUIRegistry.BindButton(transform, "Goback", () =>
        {
            AchievementUIRegistry.CloseMenu();
        }, playHoverSound: false, clickSoundId: 29);

        foreach (var category in AchievementManifest.Categories)
        {
            string cat = category;
            var tabTf = FindCategoryButton(cat);
            if (tabTf == null) continue;

            AchievementUIRegistry.BindButton(tabTf, () =>
            {
                SwitchCategory(cat);
            }, playHoverSound: false, clickSoundId: 29);
        }

        if (_pages.Count > 0)
        {
            string first = _pages.ContainsKey("Adventure") ? "Adventure" : new List<string>(_pages.Keys)[0];
            SwitchCategory(first);
        }

        TranslateStaticLabels();
    }

    private void RegisterCategoryPages(Transform maskTf)
    {
        _pages.Clear();
        foreach (var category in AchievementManifest.Categories)
        {
            var pageTf = maskTf.Find(category);
            if (pageTf == null && string.Equals(category, "Adventure", StringComparison.OrdinalIgnoreCase))
                pageTf = maskTf.Find("Achievements");
            if (pageTf == null && string.Equals(category, "Challenge", StringComparison.OrdinalIgnoreCase))
                pageTf = maskTf.Find("Achievements_1");

            if (pageTf == null) continue;

            _pages[category] = pageTf.gameObject;
            pageTf.gameObject.SetActive(false);
            BindClipsInPage(pageTf);
        }

        // Also deactivate any legacy pages not mapped to a category
        for (int i = 0; i < maskTf.childCount; i++)
        {
            var child = maskTf.GetChild(i).gameObject;
            bool mapped = false;
            foreach (var p in _pages.Values)
            {
                if (p == child) { mapped = true; break; }
            }
            if (!mapped) child.SetActive(false);
        }
    }

    private Transform? FindCategoryButton(string category)
    {
        var direct = transform.Find(category);
        if (direct != null && direct.name != "Mask") return direct;

        var maskTf = transform.Find("Mask");
        var found = FindDeepExcluding(transform, category, maskTf);
        if (found != null) return found;

        if (string.Equals(category, "Adventure", StringComparison.OrdinalIgnoreCase))
            return FindDeepExcluding(transform, "Main", maskTf);
        return null;
    }

    private static Transform? FindDeepExcluding(Transform root, string name, Transform? exclude)
    {
        if (exclude != null && root == exclude) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeepExcluding(root.GetChild(i), name, exclude);
            if (found != null) return found;
        }
        return null;
    }

    private void TranslateStaticLabels()
    {
        var bg = transform.Find("Background");
        var title = (bg != null ? bg.Find("Name") : null) ?? transform.Find("Name");
        var shadow = (bg != null ? bg.Find("Shadow") : null) ?? transform.Find("Shadow");

        if (AchievementLocalization.IsEnglish)
        {
            string windowTitle = AchievementLocalization.GetWindowTitle();
            if (title != null) AchievementUIRegistry.SetAllTexts(title, windowTitle);
            if (shadow != null) AchievementUIRegistry.SetAllTexts(shadow, windowTitle);

            var back = AchievementUIRegistry.FindDeep(transform, "Goback");
            if (back != null) AchievementUIRegistry.SetAllTexts(back, AchievementLocalization.GetBackLabel());
        }
        else
        {
            if (title != null) AchievementUIRegistry.SetAllTexts(title, "成就");
            if (shadow != null) AchievementUIRegistry.SetAllTexts(shadow, "成就");

            var back = AchievementUIRegistry.FindDeep(transform, "Goback");
            if (back != null) AchievementUIRegistry.SetAllTexts(back, "返回");
        }

        foreach (var category in AchievementManifest.Categories)
        {
            var btn = FindCategoryButton(category);
            if (btn != null)
                AchievementUIRegistry.SetAllTexts(btn, AchievementLocalization.GetCategoryLabel(category));
        }
    }

    private void BindClipsInPage(Transform pageRoot)
    {
        int count = 0;
        BindClipsRecursive(pageRoot, ref count);
        Core.LogInfo($"Bound {count} custom achievement clips in '{pageRoot.name}' (IsEnglish={AchievementLocalization.IsEnglish}).");
    }

    private void BindClipsRecursive(Transform parent, ref int count)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (AchievementManifest.TryGet(child.name, out var def))
            {
                var clip = child.GetComponent<AchievementClip>() ?? child.gameObject.AddComponent<AchievementClip>();
                clip.Bind(def.id);
                _clips.Add(clip);
                count++;
                continue;
            }
            BindClipsRecursive(child, ref count);
        }
    }

    private void SwitchCategory(string category)
    {
        if (!_pages.TryGetValue(category, out var target))
            return;

        foreach (var kv in _pages)
            kv.Value.SetActive(kv.Value == target);

        _activePage = target.transform;
    }

    public void RefreshAllClips()
    {
        foreach (var clip in _clips)
        {
            if (clip != null)
                clip.RefreshState();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AchievementUIRegistry.CloseMenu();
            return;
        }

        HandleDrag();
        HandleZoom();
    }

    private void OnEnable()
    {
        _isDragging = false;
    }

    private void OnDisable()
    {
        _isDragging = false;
    }

    private void HandleDrag()
    {
        if (_activePage == null) return;

        if (!Input.GetMouseButton(0))
        {
            _isDragging = false;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            _isDragging = true;
            _lastMouseWorld = Input.mousePosition;
            return;
        }

        if (_isDragging)
        {
            Vector3 current = Input.mousePosition;
            Vector3 delta = (current - _lastMouseWorld) * DragSpeed;
            if (delta.sqrMagnitude > 0.001f)
                _activePage.localPosition += new Vector3(delta.x, delta.y, 0f);
            _lastMouseWorld = current;
        }
    }

    private void HandleZoom()
    {
        if (_activePage == null) return;

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Approximately(scroll, 0f)) return;

        float oldScale = _activePage.localScale.x;
        float nextScale = Mathf.Clamp(oldScale * Mathf.Pow(1.15f, scroll), MinScale, MaxScale);
        if (Mathf.Approximately(nextScale, oldScale)) return;

        var parentRt = _activePage.parent != null ? _activePage.parent.GetComponent<RectTransform>() : null;
        if (parentRt != null)
        {
            var canvas = GetComponentInParent<Canvas>();
            Camera? cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, Input.mousePosition, cam, out Vector2 mouseInParent))
            {
                float ratio = nextScale / oldScale;
                Vector3 localPos = _activePage.localPosition;
                Vector2 shifted = mouseInParent - (mouseInParent - new Vector2(localPos.x, localPos.y)) * ratio;
                _activePage.localPosition = new Vector3(shifted.x, shifted.y, localPos.z);
            }
        }

        _activePage.localScale = new Vector3(nextScale, nextScale, 1f);
    }
}
