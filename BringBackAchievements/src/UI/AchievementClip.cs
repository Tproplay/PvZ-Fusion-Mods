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

    private static readonly Color LockedIconTint = new(0.10f, 0.10f, 0.10f, 1f);
    private static readonly Color LockedWindowTint = new(0.55f, 0.55f, 0.55f, 1f);

    private string _achievementId = "";
    private string _realTitle = "";
    private string _realDesc = "";
    private GameObject? _introduce;
    private GameObject? _trophy;
    private Image? _plantIconImg;
    private Image? _nodeBgImg;
    private Transform? _nameTf;
    private Image? _image;
    private Color _baseColor = Color.white;
    private Color _plantBaseColor = Color.white;
    private Color _nodeBgBaseColor = Color.white;
    private Vector3 _baseScale = Vector3.one;

    [HideFromIl2Cpp]
    internal void Bind(string achievementId)
    {
        _achievementId = achievementId;

        var uiBtn = GetComponent<UIButton>();
        if (uiBtn != null) Destroy(uiBtn);

        var col = GetComponent<Collider2D>();
        if (col != null) Destroy(col);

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
            _baseColor = AchievementManifest.GetDifficultyColor(_achievementId);
        }

        _baseScale = transform.localScale;

        AchievementLocalization.TryGetEntry(_achievementId, out _realTitle, out _realDesc);

        _nameTf = AchievementUIRegistry.FindDeep(transform, "Name");
        _trophy = AchievementUIRegistry.FindDeep(transform, "Trophy")?.gameObject;

        // Locate plant icon (direct child "Image" or inside Window)
        _plantIconImg = FindImage(transform, "Image")
            ?? FindImage(transform.Find("Window") ?? transform, "PlantIcon", "Icon", "Image", "Sprite");
        if (_plantIconImg != null)
            _plantBaseColor = _plantIconImg.color;

        _nodeBgImg = FindImage(transform, "background");
        if (_nodeBgImg != null)
            _nodeBgBaseColor = _nodeBgImg.color;

        _introduce = transform.Find("Introduce")?.gameObject
            ?? (transform.childCount > 0 ? transform.GetChild(0).gameObject : null);

        if (_introduce != null)
            _introduce.SetActive(false);

        RefreshState();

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
    private static Image? FindImage(Transform parent, params string[] names)
    {
        foreach (string name in names)
        {
            var tf = parent.Find(name);
            if (tf == null) continue;
            var img = tf.GetComponent<Image>();
            if (img != null) return img;
        }
        return null;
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
    public void RefreshState()
    {
        bool unlocked = AchievementManager.IsUnlocked(_achievementId);
        bool visible = AchievementManager.IsVisible(_achievementId);

        if (_trophy != null)
            _trophy.SetActive(unlocked);

        if (_nameTf != null)
            AchievementUIRegistry.SetAllTexts(_nameTf, visible ? _realTitle : AchievementLocalization.GetLockedTitle());

        // Minecraft Java-style low-brightness silhouette when locked behind parent prerequisite
        if (_plantIconImg != null)
        {
            _plantIconImg.gameObject.SetActive(true);
            _plantIconImg.color = visible ? _plantBaseColor : LockedIconTint;
        }

        if (_nodeBgImg != null)
            _nodeBgImg.color = visible ? _nodeBgBaseColor : LockedWindowTint;

        if (_image != null)
            _image.color = visible ? _baseColor : new Color(_baseColor.r * LockedWindowTint.r, _baseColor.g * LockedWindowTint.g, _baseColor.b * LockedWindowTint.b, _baseColor.a);

        if (_introduce != null)
        {
            string desc = visible ? _realDesc : AchievementLocalization.GetLockedDescription();
            var tMain = AchievementUIRegistry.FindDeep(_introduce.transform, "text");
            var tShadow = AchievementUIRegistry.FindDeep(_introduce.transform, "text2");
            ConfigureDescText(tMain, desc);
            ConfigureDescText(tShadow, desc);
        }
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
