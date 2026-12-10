using System;
using System.Collections.Generic;
using BringBackAchievements.Data;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAchievements.UI;

public class AchievementMenu : MonoBehaviour
{
    public AchievementMenu(IntPtr ptr) : base(ptr) { }

    private GameObject? _defaultPage;
    private GameObject? _challengePage;
    private Transform? _activePage;
    private readonly List<AchievementClip> _clips = new();

    private bool _isDragging;
    private Vector3 _lastMouseWorld;
    private const float DragSpeed = 1.0f;
    private const float MinScale = 0.5f;
    private const float MaxScale = 1.8f;

    private void Awake()
    {
        // Disable raycastTarget on decorative graphics (Lines, Introduce, etc.) to eliminate UI raycast lag
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null) g.raycastTarget = false;
        }
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            if (col != null) Destroy(col);
        }

        // Full-screen raycast blocker on root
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

            _defaultPage = maskTf.Find("Achievements")?.gameObject;
            _challengePage = maskTf.Find("Achievements_1")?.gameObject;
        }

        if (_defaultPage != null)
        {
            _defaultPage.SetActive(true);
            _activePage = _defaultPage.transform;
            BindClipsInPage(_defaultPage.transform);
        }

        if (_challengePage != null)
        {
            _challengePage.SetActive(false);
            BindClipsInPage(_challengePage.transform);
        }

        AchievementUIRegistry.BindButton(transform, "Goback", () =>
        {
            AchievementUIRegistry.CloseMenu();
        }, playHoverSound: false, clickSoundId: 29);

        AchievementUIRegistry.BindButton(transform, "Main", () =>
        {
            SwitchPage(_defaultPage);
        }, playHoverSound: false, clickSoundId: 29);

        AchievementUIRegistry.BindButton(transform, "Challenge", () =>
        {
            SwitchPage(_challengePage);
        }, playHoverSound: false, clickSoundId: 29);

        TranslateStaticLabels();
    }

    private void TranslateStaticLabels()
    {
        var bg = transform.Find("Background");
        var title = (bg != null ? bg.Find("Name") : null) ?? transform.Find("Name");
        var shadow = (bg != null ? bg.Find("Shadow") : null) ?? transform.Find("Shadow");

        if (AchievementLocalization.IsEnglish)
        {
            if (title != null) AchievementUIRegistry.SetAllTexts(title, "Achievements");
            if (shadow != null) AchievementUIRegistry.SetAllTexts(shadow, "Achievements");

            var back = AchievementUIRegistry.FindDeep(transform, "Goback");
            if (back != null) AchievementUIRegistry.SetAllTexts(back, "Back");

            var main = AchievementUIRegistry.FindDeep(transform, "Main");
            if (main != null) AchievementUIRegistry.SetAllTexts(main, "Normal");

            var challenge = AchievementUIRegistry.FindDeep(transform, "Challenge");
            if (challenge != null) AchievementUIRegistry.SetAllTexts(challenge, "Challenge");
        }
        else
        {
            if (title != null) AchievementUIRegistry.SetAllTexts(title, "成就");
            if (shadow != null) AchievementUIRegistry.SetAllTexts(shadow, "成就");
        }
    }

    private void BindClipsInPage(Transform pageRoot)
    {
        int count = 0;
        BindClipsRecursive(pageRoot, ref count);
        Core.LogInfo($"Bound {count} achievement clips in '{pageRoot.name}' (IsEnglish={AchievementLocalization.IsEnglish}).");
    }

    private void BindClipsRecursive(Transform parent, ref int count)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (TryResolveClipAchievement(child, parent, out var ach))
            {
                var clip = child.GetComponent<AchievementClip>() ?? child.gameObject.AddComponent<AchievementClip>();
                clip.Bind(ach);
                _clips.Add(clip);
                count++;
                continue;
            }
            BindClipsRecursive(child, ref count);
        }
    }

    private static bool TryResolveClipAchievement(Transform child, Transform parent, out Achievement ach)
    {
        switch (child.name)
        {
            case "SuperCherryShooter_1": ach = Achievement.UltimateGatling; return true;
            case "Jackson": ach = Achievement.JacksonZombie; return true;
            case "HypnoEmp": ach = Achievement.HypnoEmperor; return true;
            case "HypnoEmp_1": ach = Achievement.SuperFume; return true;
            case "HypnoEmp_2": ach = Achievement.UltimateFume; return true;
            case "HypnoEmp_3": ach = Achievement.UltimteGloom; return true;
            case "CattailLour": ach = Achievement.Cattailour; return true;
        }

        if (Enum.TryParse<Achievement>(child.name, ignoreCase: true, out ach))
        {
            if (ach == Achievement.Welcome && parent.name == "Achievements_1")
                ach = Achievement.WelcomeChallenge;
            return true;
        }

        return false;
    }

    private void SwitchPage(GameObject? page)
    {
        if (page == null) return;
        if (_defaultPage != null) _defaultPage.SetActive(_defaultPage == page);
        if (_challengePage != null) _challengePage.SetActive(_challengePage == page);
        _activePage = page.transform;
    }

    public void RefreshAllClips()
    {
        foreach (var clip in _clips)
        {
            if (clip != null)
                clip.RefreshUnlockedState();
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

        float nextScale = Mathf.Clamp(_activePage.localScale.x + scroll * 0.1f, MinScale, MaxScale);
        _activePage.localScale = new Vector3(nextScale, nextScale, 1f);
    }
}
