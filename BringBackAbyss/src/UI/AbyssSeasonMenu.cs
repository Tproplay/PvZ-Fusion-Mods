using System;
using BringBackAbyss.Data;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.UI;

[HarmonyPatch(typeof(BaseMenu), nameof(BaseMenu.PopMenu))]
public static class AbyssS2ReturnPatch
{
    public static bool OpenedFromSeasonMenu;

    private static void Postfix(BaseMenu __instance)
    {
        if (!OpenedFromSeasonMenu) return;
        if (__instance == null || __instance.uIType != UIType.AbyssMenu) return;

        OpenedFromSeasonMenu = false;
        if (AbyssSeasonMenu.Instance != null)
        {
            AbyssSeasonMenu.Instance.gameObject.SetActive(true);
            AbyssSeasonMenu.Instance.transform.SetAsLastSibling();
            GameAPP.Instance?.PlayMusic(MusicType.SelectCard);
        }
    }
}

public class AbyssSeasonMenu : MonoBehaviour
{
    public AbyssSeasonMenu(IntPtr ptr) : base(ptr) { }

    internal static AbyssSeasonMenu? Instance { get; private set; }

    private bool _initialized;

    [HideFromIl2Cpp]
    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Instance = this;

        GameAPP.Instance?.PlayMusic(MusicType.SelectCard);

        string titleText = AbyssLocalization.T("Abyss Challenge", "深渊挑战");
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, titleText);
        var titleShadow = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (titleShadow != null)
            AbyssLocalization.SetAllTexts(titleShadow, titleText);

        var levels = AbyssUIRegistry.FindDeep(transform, "Levels");
        if (levels != null)
        {
            for (int i = 0; i < levels.childCount; i++)
            {
                var child = levels.GetChild(i);
                if (child == null) continue;
                child.gameObject.SetActive(child.name == "FirstBtns");
            }

            var firstBtns = levels.Find("FirstBtns");
            if (firstBtns != null)
            {
                Transform? templateCard = null;
                for (int i = 0; i < firstBtns.childCount; i++)
                {
                    var btnObj = firstBtns.GetChild(i);
                    if (btnObj == null) continue;
                    bool isTemplate = btnObj.name == "Advanture";
                    btnObj.gameObject.SetActive(isTemplate);
                    if (isTemplate)
                        templateCard = btnObj;
                }

                if (templateCard != null)
                {
                    var s2Go = UnityEngine.Object.Instantiate(templateCard.gameObject, firstBtns, false);
                    s2Go.name = "Season2";
                    s2Go.transform.SetSiblingIndex(templateCard.GetSiblingIndex() + 1);
                    s2Go.SetActive(true);

                    // Disable any LayoutGroup on FirstBtns so our explicit side-by-side positions apply
                    var layout = firstBtns.GetComponent<LayoutGroup>();
                    if (layout != null) layout.enabled = false;

                    var s1Rect = templateCard.GetComponent<RectTransform>();
                    var s2Rect = s2Go.GetComponent<RectTransform>();
                    if (s1Rect != null && s2Rect != null)
                    {
                        float y = s1Rect.anchoredPosition.y;
                        s1Rect.anchoredPosition = new Vector2(-140f, y);
                        s2Rect.anchoredPosition = new Vector2(140f, y);
                    }

                    SetupSeasonCard(templateCard, firstBtns, "Season 1", "S1赛季", OpenSeason1);
                    SetupSeasonCard(s2Go.transform, firstBtns, "Season 2", "S2赛季", OpenSeason2);
                }
            }
        }

        AbyssUIRegistry.BindDeep(transform, "Goback", ReturnToMainMenu, "Back", "返回");
        AbyssUIRegistry.ApplyGameFont(gameObject);
    }

    [HideFromIl2Cpp]
    private static void SetupSeasonCard(Transform btnObj, Transform firstBtns, string enLabel, string zhLabel, Action onClick)
    {
        foreach (var uiBtn in btnObj.GetComponentsInChildren<UIButton>(true))
        {
            if (uiBtn != null) UnityEngine.Object.Destroy(uiBtn);
        }
        foreach (var col in btnObj.GetComponentsInChildren<Collider2D>(true))
        {
            if (col != null) UnityEngine.Object.Destroy(col);
        }

        var windowTf = btnObj.Find("Window");
        if (windowTf != null)
            windowTf.gameObject.SetActive(true);

        var nameTf = AbyssUIRegistry.FindDeep(btnObj, "Name");
        if (nameTf != null)
        {
            nameTf.gameObject.SetActive(true);
            AbyssLocalization.SetAllTexts(nameTf, AbyssLocalization.T(enLabel, zhLabel));
        }
        else
        {
            AbyssLocalization.SetAllTexts(btnObj, AbyssLocalization.T(enLabel, zhLabel));
        }

        // Bind directly to the card root (which holds the Image component; child "Image" has no Image/Sprite)
        AbyssUIRegistry.BindDeep(firstBtns, btnObj.name, onClick, null, null, playHoverSound: false, clickSoundId: 29);

        var btn = btnObj.GetComponent<Button>();
        if (btn != null)
            btn.transition = Selectable.Transition.None;

        // Match native UIBtn hover behavior: swap Window sprite + click cursor (no tint/scale)
        var windowImg = windowTf?.GetComponent<Image>();
        if (windowImg != null)
        {
            windowImg.raycastTarget = true;
            var originSprite = windowImg.sprite;
            var highlightSprite = LoadWindowHighlightSprite();
            var cardRect = btnObj.GetComponent<RectTransform>();
            var originPos = cardRect != null ? cardRect.anchoredPosition : Vector2.zero;

            var trigger = btnObj.GetComponent<UnityEngine.EventSystems.EventTrigger>()
                ?? btnObj.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();

            var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
            };
            enterEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                if (highlightSprite != null)
                    windowImg.sprite = highlightSprite;
                GameAPP.PlaySound(27, 0.5f, 1f);
                CursorChange.SetClickCursor();
            }));
            trigger.triggers.Add(enterEntry);

            var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit
            };
            exitEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                windowImg.sprite = originSprite;
                if (cardRect != null)
                    cardRect.anchoredPosition = originPos;
                CursorChange.SetDefaultCursor();
            }));
            trigger.triggers.Add(exitEntry);
        }
    }

    [HideFromIl2Cpp]
    private static Sprite? LoadWindowHighlightSprite()
    {
        var sprite = Resources.Load<Sprite>("ui/spirte/gamemenu/Challenge_Window_Highlight");
        if (sprite != null) return sprite;

        foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
        {
            if (s != null && s.name == "Challenge_Window_Highlight")
                return s;
        }
        return null;
    }

    public void OpenSeason1()
    {
        CursorChange.SetDefaultCursor();
        AbyssUIRegistry.OpenMenu("AbyssMenu");
    }

    public void OpenSeason2()
    {
        CursorChange.SetDefaultCursor();
        gameObject.SetActive(false);
        Season2.AbyssS2UI.OpenMenu("AbyssMenu");
    }

    public void ReturnToMainMenu()
    {
        AbyssS2ReturnPatch.OpenedFromSeasonMenu = false;
        CursorChange.SetDefaultCursor();
        GameAPP.Instance?.PlayMusic(MusicType.MainMenu);
        AbyssUIRegistry.CloseTopMenu();
    }
}
