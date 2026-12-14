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

    private void OnMouseUpAsButton()
    {
        AbyssUIRegistry.OpenMenu("AbyssMenu");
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
            btn.colors = ColorBlock.defaultColorBlock;
            btn.interactable = true;
            btn.onClick.AddListener((Action)(() =>
            {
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
                GameAPP.PlaySound(27, 0.5f, 1f); // Bleep
            }));
            trigger.triggers.Add(enterEntry);

            var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
            };
            downEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
            {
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
