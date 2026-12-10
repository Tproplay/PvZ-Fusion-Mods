using System;
using BringBackAchievements.Data;
using BringBackAchievements.Systems;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BringBackAchievements.UI;

public class AchievementClip : MonoBehaviour
{
    public AchievementClip(IntPtr ptr) : base(ptr) { }

    private Achievement _achievement;
    private GameObject? _introduce;
    private GameObject? _trophy;
    private Image? _image;
    private Color _baseColor = Color.white;
    private Vector3 _baseScale = Vector3.one;

    [HideFromIl2Cpp]
    internal void Bind(Achievement achievement)
    {
        _achievement = achievement;

        var uiBtn = GetComponent<UIButton>();
        if (uiBtn != null) Destroy(uiBtn);

        var col = GetComponent<Collider2D>();
        if (col != null) Destroy(col);

        // Disable raycastTarget on all child graphics so only the clip icon/window receives pointer events
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null) g.raycastTarget = false;
        }

        _image = transform.Find("Window")?.GetComponent<Image>()
            ?? GetComponent<Image>()
            ?? GetComponentInChildren<Image>(true);

        if (_image != null)
        {
            _image.raycastTarget = true;
            _baseColor = _image.color;
        }

        _baseScale = transform.localScale;

        AchievementLocalization.TryGetEntry(_achievement, out string title, out string desc);

        // Title is in Window/Name (or Name) as TextMeshProUGUI
        var nameTf = AchievementUIRegistry.FindDeep(transform, "Name");
        if (nameTf != null)
        {
            AchievementUIRegistry.SetAllTexts(nameTf, title);
        }

        // Description + shadow are in child "Introduce" ("text" and "text2")
        _introduce = transform.Find("Introduce")?.gameObject
            ?? (transform.childCount > 0 ? transform.GetChild(0).gameObject : null);

        if (_introduce != null)
        {
            _introduce.SetActive(false);

            var tMain = AchievementUIRegistry.FindDeep(_introduce.transform, "text");
            var tShadow = AchievementUIRegistry.FindDeep(_introduce.transform, "text2");

            ConfigureDescText(tMain, desc);
            ConfigureDescText(tShadow, desc);
        }

        _trophy = AchievementUIRegistry.FindDeep(transform, "Trophy")?.gameObject;

        RefreshUnlockedState();

        var triggerObj = _image != null ? _image.gameObject : gameObject;
        var trigger = triggerObj.GetComponent<EventTrigger>() ?? triggerObj.AddComponent<EventTrigger>();
        trigger.triggers.Clear();

        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ => OnHoverEnter()));
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ => OnHoverExit()));
        trigger.triggers.Add(exit);
    }

    [HideFromIl2Cpp]
    private static void ConfigureDescText(Transform? target, string desc)
    {
        if (target == null) return;
        foreach (var tmp in target.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp == null) continue;
            tmp.text = desc;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20f;
            tmp.fontSizeMax = 44f;
            tmp.fontSize = 36f;
            tmp.alignment = TextAlignmentOptions.Center;
        }
        foreach (var tmp in target.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp == null) continue;
            tmp.text = desc;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20f;
            tmp.fontSizeMax = 44f;
            tmp.fontSize = 36f;
            tmp.alignment = TextAlignmentOptions.Center;
        }
        foreach (var txt in target.GetComponentsInChildren<Text>(true))
        {
            if (txt == null) continue;
            txt.text = desc;
        }
    }

    [HideFromIl2Cpp]
    public void RefreshUnlockedState()
    {
        bool unlocked = AchievementManager.CheckAchievement(_achievement);

        if (_trophy != null)
            _trophy.SetActive(unlocked);

        if (_image != null)
            _image.color = _baseColor;
    }

    private void OnHoverEnter()
    {
        if (_introduce != null)
            _introduce.SetActive(true);
        transform.SetAsLastSibling();
        transform.localScale = _baseScale * 1.08f;
        try { GameAPP.PlaySound(27, 0.35f, 1f); } catch { }
    }

    private void OnHoverExit()
    {
        if (_introduce != null)
            _introduce.SetActive(false);
        transform.localScale = _baseScale;
    }
}
