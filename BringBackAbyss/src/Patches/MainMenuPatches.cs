using System;
using BringBackAbyss.Data;
using BringBackAbyss.Systems;
using BringBackAbyss.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.Patches;

public class OldAbyssEnterButton : MonoBehaviour
{
    public OldAbyssEnterButton(IntPtr ptr) : base(ptr) { }

    private Button? _button;
    private CanvasGroup? _canvasGroup;
    private MainMenu? _mainMenu;
    private bool _isBlocked;

    public bool IsBlocked => _isBlocked;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void Init(Button button, CanvasGroup canvasGroup, MainMenu mainMenu)
    {
        _button = button;
        _canvasGroup = canvasGroup;
        _mainMenu = mainMenu;
        _isBlocked = false;
        UpdatePopupBlockState();
    }

    private void Update()
    {
        UpdatePopupBlockState();
    }

    private static bool IsBlockingPopupActive(MainMenu? mainMenu)
    {
        if (mainMenu != null && !mainMenu.Interactable)
            return true;

        var canvasUp = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : null;
        if (canvasUp == null) return false;

        var notice = canvasUp.Find("NoticePauseMenu(Clone)");
        if (notice != null && notice.gameObject.activeInHierarchy) return true;

        var pause = canvasUp.Find("PauseMenu_mainMenu(Clone)");
        if (pause != null && pause.gameObject.activeInHierarchy) return true;

        return false;
    }

    private void UpdatePopupBlockState()
    {
        bool blocked = IsBlockingPopupActive(_mainMenu);
        if (blocked == _isBlocked) return;
        _isBlocked = blocked;

        if (_button != null) _button.interactable = !blocked;
        if (_canvasGroup != null)
        {
            _canvasGroup.interactable = !blocked;
            _canvasGroup.blocksRaycasts = !blocked;
        }
    }
}

[HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Start))]
public static class MainMenuStartPatch
{
    private static void Postfix(MainMenu __instance)
    {
        AbyssManager.Instance.IsInOldAbyss = false;
        try
        {
            if (__instance == null) return;
            AbyssLocalization.DetectLanguage(__instance.gameObject);
            AbyssUIRegistry.RegisterAll();
            Season2.AbyssS2UI.RegisterAll();
            AbyssAssetLoader.EnsureLoaded();
            Season2.AbyssS2AssetLoader.EnsureLoaded();
            AbyssLocalization.Preload();
            AbyssUIRegistry.GetGameFont();

            if (__instance.gameObject.name.Contains("travel", StringComparison.OrdinalIgnoreCase))
            {
                var existing = AbyssUIRegistry.FindDeep(__instance.transform, "OldAbyssEnter");
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            var parent = __instance.GardenEnter != null
                ? __instance.GardenEnter.transform.parent
                : (__instance.MystriousEnter != null
                    ? __instance.MystriousEnter.transform.parent
                    : __instance.transform);

            if (parent.Find("OldAbyssEnter") != null)
            {
                if (AbyssS1.OpenAbyssMenuOnMainMenu)
                {
                    AbyssS1.OpenAbyssMenuOnMainMenu = false;
                    AbyssUIRegistry.OpenMenu("AbyssSeasonMenu");
                    AbyssUIRegistry.OpenMenu("AbyssMenu");
                }
                else if (Season2.AbyssS2Manager.OpenSeason2OnMainMenu)
                {
                    Season2.AbyssS2Manager.OpenSeason2OnMainMenu = false;
                    AbyssUIRegistry.OpenMenu("AbyssSeasonMenu");
                    AbyssSeasonMenu.Instance?.OpenSeason2();
                }
                return;
            }

            // Create a fresh GameObject so MainMenu's fade-in Animator/CanvasGroup on GardenEnter never dims it
            var btnObj = new GameObject("OldAbyssEnter");
            btnObj.layer = 5;
            btnObj.transform.SetParent(parent, false);

            var cg = btnObj.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            cg.ignoreParentGroups = true;

            var (normalSprite, hoverSprite) = AbyssLocalization.LoadEntranceSprites();

            var rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(295.5f, -28.3f);
            rt.sizeDelta = new Vector2(343f, 543f);
            rt.localScale = new Vector3(0.23986f, 0.23986f, 0.23986f);

            var img = btnObj.AddComponent<Image>();
            img.raycastTarget = true;
            img.color = Color.white;
            if (normalSprite != null)
            {
                img.sprite = normalSprite;
                img.preserveAspect = true;
            }

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = ColorBlock.defaultColorBlock;
            colors.disabledColor = Color.white;
            btn.colors = colors;
            btn.interactable = true;

            var enterComp = btnObj.AddComponent<OldAbyssEnterButton>();
            enterComp.Init(btn, cg, __instance);

            btn.onClick.AddListener((Action)(() =>
            {
                if (enterComp != null && enterComp.IsBlocked) return;
                AbyssUIRegistry.OpenMenu("AbyssSeasonMenu");
            }));

            if (normalSprite != null && hoverSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = hoverSprite,
                    pressedSprite = hoverSprite,
                    selectedSprite = hoverSprite
                };
            }

            var trigger = btnObj.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
            };
            enterEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                if (enterComp != null && enterComp.IsBlocked) return;
                GameAPP.PlaySound(27, 0.5f, 1f); // Bleep
            }));
            trigger.triggers.Add(enterEntry);

            var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
            };
            downEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
                if (enterComp != null && enterComp.IsBlocked) return;
                GameAPP.PlaySound(28, 0.5f, 1f); // GraveButton (instant on press)
            }));
            trigger.triggers.Add(downEntry);

            if (AbyssS1.OpenAbyssMenuOnMainMenu)
            {
                AbyssS1.OpenAbyssMenuOnMainMenu = false;
                AbyssUIRegistry.OpenMenu("AbyssSeasonMenu");
                AbyssUIRegistry.OpenMenu("AbyssMenu");
            }
            else if (Season2.AbyssS2Manager.OpenSeason2OnMainMenu)
            {
                Season2.AbyssS2Manager.OpenSeason2OnMainMenu = false;
                AbyssUIRegistry.OpenMenu("AbyssSeasonMenu");
                AbyssSeasonMenu.Instance?.OpenSeason2();
            }

            BringBackAbyss.Core.LogInfo($"Added OldAbyssEnter button (sprite={(normalSprite != null ? "深渊入口" : "fallback")}, lang={(AbyssLocalization.IsEnglish ? "en" : "zh")}).");
        }
        catch (Exception ex)
        {
            BringBackAbyss.Core.LogError($"MainMenuStartPatch error: {ex}");
        }
    }
}
