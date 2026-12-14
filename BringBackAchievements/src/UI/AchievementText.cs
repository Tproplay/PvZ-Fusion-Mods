using System;
using System.Collections.Generic;
using BringBackAchievements.Data;
using BringBackAchievements.Systems;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAchievements.UI;

public class AchievementText : MonoBehaviour
{
    public AchievementText(IntPtr ptr) : base(ptr) { }

    public static AchievementText? Instance { get; private set; }

    private struct ToastEntry
    {
        public string Header;
        public string Title;
        public Color TitleColor;
        public float HoldDuration;
        public Sprite? Icon;
    }

    private enum ToastPhase
    {
        Idle,
        SlideIn,
        Hold,
        SlideOut
    }

    private const float SlideDuration = 0.28f;
    private const float DefaultHoldDuration = 3.0f;
    private const float ToastScale = 0.65f;
    private const float VisibleMarginX = -24f;
    private const float TopMarginY = -24f;
    private const float NoIconShiftX = -68f;

    private readonly Queue<ToastEntry> _queue = new();
    private RectTransform? _rt;
    private TMP_Text? _headerText;
    private TMP_Text? _headerShadowText;
    private TMP_Text? _titleText;
    private TMP_Text? _titleShadowText;
    private float _headerBaseLeftX;
    private float _headerShadowBaseLeftX;
    private float _titleBaseLeftX;
    private float _titleShadowBaseLeftX;
    private Image? _iconImage;
    private ToastPhase _phase = ToastPhase.Idle;
    private float _phaseTimer;
    private float _holdDuration = DefaultHoldDuration;
    private float _hiddenX = 420f;

    private void Awake()
    {
        Instance = this;
        _rt = GetComponent<RectTransform>();
        if (_rt != null)
        {
            _rt.anchorMin = new Vector2(1f, 1f);
            _rt.anchorMax = new Vector2(1f, 1f);
            _rt.pivot = new Vector2(1f, 1f);
            _rt.localScale = new Vector3(ToastScale, ToastScale, 1f);
            _hiddenX = Mathf.Max(300f, _rt.sizeDelta.x * ToastScale + 40f);
            _rt.anchoredPosition = new Vector2(_hiddenX, TopMarginY);
        }

        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null) g.raycastTarget = false;
        }

        var headerTf = AchievementUIRegistry.FindDeep(transform, "Header") ?? transform.Find("text");
        var headerShadowTf = AchievementUIRegistry.FindDeep(transform, "Header_shadow");
        var titleTf = AchievementUIRegistry.FindDeep(transform, "Title") ?? transform.Find("text_1");
        var titleShadowTf = AchievementUIRegistry.FindDeep(transform, "Title_shadow");
        var iconTf = AchievementUIRegistry.FindDeep(transform, "Icon");

        if (headerTf != null)
        {
            _headerText = headerTf.GetComponent<TMP_Text>();
            if (_headerText != null) _headerBaseLeftX = _headerText.rectTransform.offsetMin.x;
        }
        if (headerShadowTf != null)
        {
            _headerShadowText = headerShadowTf.GetComponent<TMP_Text>();
            if (_headerShadowText != null) _headerShadowBaseLeftX = _headerShadowText.rectTransform.offsetMin.x;
        }
        if (titleTf != null)
        {
            _titleText = titleTf.GetComponent<TMP_Text>();
            if (_titleText != null) _titleBaseLeftX = _titleText.rectTransform.offsetMin.x;
        }
        if (titleShadowTf != null)
        {
            _titleShadowText = titleShadowTf.GetComponent<TMP_Text>();
            if (_titleShadowText != null) _titleShadowBaseLeftX = _titleShadowText.rectTransform.offsetMin.x;
        }
        if (iconTf != null) _iconImage = iconTf.GetComponent<Image>();

        gameObject.SetActive(false);
    }

    public static void ShowAchievementToast(string achievementId, string achievementTitle, float duration = DefaultHoldDuration)
    {
        string header = AchievementLocalization.GetToastHeader();
        Color titleColor = AchievementManifest.GetDifficultyColor(achievementId);
        Sprite? icon = TryResolveAchievementIcon(achievementId);
        EnqueueInternal(header, achievementTitle, titleColor, icon, duration);
    }

    public static void ShowToast(string message, float duration = DefaultHoldDuration)
    {
        EnqueueInternal(AchievementLocalization.GetToastHeader(), message, Color.white, null, duration);
    }

    [HideFromIl2Cpp]
    private static void EnqueueInternal(string header, string title, Color titleColor, Sprite? icon, float duration)
    {
        try
        {
            EnsureInstance();
            if (Instance == null) return;

            Instance._queue.Enqueue(new ToastEntry
            {
                Header = header,
                Title = title,
                TitleColor = titleColor,
                HoldDuration = duration,
                Icon = icon
            });

            if (Instance._phase == ToastPhase.Idle)
            {
                Instance.ShowNext();
            }
        }
        catch (Exception ex)
        {
            Core.LogWarning($"ShowToast failed: {ex.Message}");
        }
    }

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        AchievementUIRegistry.RegisterAll();
        var parent = GameAPP.canvasUp != null
            ? GameAPP.canvasUp.transform
            : (GameAPP.canvas != null ? GameAPP.canvas.transform : null);

        if (parent == null) return;

        var prefab = AchievementAssetLoader.LoadPrefab("AchievementToast");
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, parent);
            go.name = "AchievementToast";
        }
        else
        {
            go = CreateFallbackToast(parent);
        }

        AchievementUIRegistry.ApplyGameFont(go);
        Instance = go.GetComponent<AchievementText>() ?? go.AddComponent<AchievementText>();
    }

    [HideFromIl2Cpp]
    private static GameObject CreateFallbackToast(Transform parent)
    {
        var root = new GameObject("AchievementToast");
        root.layer = 5;
        root.transform.SetParent(parent, false);

        var rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(1f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(1f, 1f);
        rootRt.sizeDelta = new Vector2(380f, 96f);
        rootRt.anchoredPosition = new Vector2(420f, TopMarginY);

        var bgImg = root.AddComponent<Image>();
        var bgSprite = AchievementAssetLoader.LoadSprite("AbyssBuffBank");
        if (bgSprite != null)
        {
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            if (bgSprite.border != Vector4.zero)
                bgImg.type = Image.Type.Sliced;
        }
        else
        {
            bgImg.color = new Color(0.14f, 0.14f, 0.14f, 0.94f);
        }
        bgImg.raycastTarget = false;

        var iconGo = new GameObject("Icon");
        iconGo.layer = 5;
        iconGo.transform.SetParent(root.transform, false);
        var iconRt = iconGo.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.sizeDelta = new Vector2(60f, 60f);
        iconRt.anchoredPosition = new Vector2(18f, 0f);
        var iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconGo.SetActive(false);

        var headerGo = new GameObject("Header");
        headerGo.layer = 5;
        headerGo.transform.SetParent(root.transform, false);
        var headerRt = headerGo.AddComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 0.5f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.offsetMin = new Vector2(90f, 2f);
        headerRt.offsetMax = new Vector2(-18f, -14f);
        var headerTmp = headerGo.AddComponent<TextMeshProUGUI>();
        headerTmp.text = "Achievement Made:";
        headerTmp.color = new Color(1f, 0.92f, 0.35f, 1f);
        headerTmp.enableAutoSizing = true;
        headerTmp.fontSizeMin = 14f;
        headerTmp.fontSizeMax = 24f;
        headerTmp.fontSize = 22f;
        headerTmp.alignment = TextAlignmentOptions.BottomLeft;
        headerTmp.raycastTarget = false;

        var titleGo = new GameObject("Title");
        titleGo.layer = 5;
        titleGo.transform.SetParent(root.transform, false);
        var titleRt = titleGo.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 0.5f);
        titleRt.offsetMin = new Vector2(90f, 14f);
        titleRt.offsetMax = new Vector2(-18f, -2f);
        var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "";
        titleTmp.color = Color.white;
        titleTmp.enableAutoSizing = true;
        titleTmp.fontSizeMin = 14f;
        titleTmp.fontSizeMax = 24f;
        titleTmp.fontSize = 22f;
        titleTmp.alignment = TextAlignmentOptions.TopLeft;
        titleTmp.raycastTarget = false;

        return root;
    }

    [HideFromIl2Cpp]
    private static Sprite? TryResolveAchievementIcon(string achievementId)
    {
        if (string.IsNullOrEmpty(achievementId)) return null;
        try
        {
            var menuPrefab = AchievementAssetLoader.LoadPrefab("AchievementMenu");
            if (menuPrefab == null) return null;
            var nodeTf = AchievementUIRegistry.FindDeep(menuPrefab.transform, achievementId);
            if (nodeTf == null) return null;

            var directImgTf = nodeTf.Find("Image");
            var img = directImgTf != null ? directImgTf.GetComponent<Image>() : null;
            if (img == null)
            {
                var windowTf = nodeTf.Find("Window");
                if (windowTf != null)
                {
                    var iconTf = windowTf.Find("Image") ?? windowTf.Find("Icon");
                    img = iconTf != null ? iconTf.GetComponent<Image>() : null;
                }
            }
            return img != null ? img.sprite : null;
        }
        catch
        {
            return null;
        }
    }

    [HideFromIl2Cpp]
    private void ShowNext()
    {
        if (_queue.Count == 0)
        {
            _phase = ToastPhase.Idle;
            gameObject.SetActive(false);
            return;
        }

        var next = _queue.Dequeue();
        if (_headerText != null) _headerText.text = next.Header;
        if (_headerShadowText != null) _headerShadowText.text = next.Header;
        if (_titleText != null)
        {
            _titleText.text = next.Title;
            _titleText.color = next.TitleColor;
        }
        if (_titleShadowText != null) _titleShadowText.text = next.Title;
        if (_iconImage != null)
        {
            bool hasIcon = next.Icon != null;
            _iconImage.gameObject.SetActive(hasIcon);
            if (hasIcon) _iconImage.sprite = next.Icon;
        }

        AdjustTextLeftPadding(next.Icon != null);

        _holdDuration = next.HoldDuration > 0f ? next.HoldDuration : DefaultHoldDuration;
        _phase = ToastPhase.SlideIn;
        _phaseTimer = 0f;

        if (_rt != null)
            _rt.anchoredPosition = new Vector2(_hiddenX, TopMarginY);

        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        try { GameAPP.PlaySound((int)SoundType.Prize, 0.7f, 1f); } catch { }
    }

    [HideFromIl2Cpp]
    private void AdjustTextLeftPadding(bool hasIcon)
    {
        float shift = hasIcon ? 0f : NoIconShiftX;
        SetLeftOffset(_headerText, _headerBaseLeftX + shift);
        SetLeftOffset(_headerShadowText, _headerShadowBaseLeftX + shift);
        SetLeftOffset(_titleText, _titleBaseLeftX + shift);
        SetLeftOffset(_titleShadowText, _titleShadowBaseLeftX + shift);
    }

    [HideFromIl2Cpp]
    private static void SetLeftOffset(TMP_Text? text, float left)
    {
        if (text == null) return;
        var rt = text.rectTransform;
        rt.offsetMin = new Vector2(left, rt.offsetMin.y);
    }

    private void Update()
    {
        if (_phase == ToastPhase.Idle) return;

        float dt = Time.unscaledDeltaTime;
        _phaseTimer += dt;

        switch (_phase)
        {
            case ToastPhase.SlideIn:
            {
                float t = Mathf.Clamp01(_phaseTimer / SlideDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                if (_rt != null)
                    _rt.anchoredPosition = new Vector2(Mathf.Lerp(_hiddenX, VisibleMarginX, eased), TopMarginY);
                if (t >= 1f)
                {
                    _phase = ToastPhase.Hold;
                    _phaseTimer = 0f;
                }
                break;
            }
            case ToastPhase.Hold:
            {
                if (_phaseTimer >= _holdDuration)
                {
                    _phase = ToastPhase.SlideOut;
                    _phaseTimer = 0f;
                }
                break;
            }
            case ToastPhase.SlideOut:
            {
                float t = Mathf.Clamp01(_phaseTimer / SlideDuration);
                float eased = t * t;
                if (_rt != null)
                    _rt.anchoredPosition = new Vector2(Mathf.Lerp(VisibleMarginX, _hiddenX, eased), TopMarginY);
                if (t >= 1f)
                {
                    ShowNext();
                }
                break;
            }
        }
    }
}
