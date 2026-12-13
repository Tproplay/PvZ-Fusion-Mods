using System;
using BringBackAchievements.Data;
using BringBackAchievements.Systems;
using BringBackAchievements.UI;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BringBackAchievements.Patches;

public class MainMenuNameboardAnimator : MonoBehaviour
{
    public MainMenuNameboardAnimator(IntPtr ptr) : base(ptr) { }

    private RectTransform? _nameboard2Rt;
    private RectTransform? _achievementsRt;
    private float _lastWrittenNbY = float.NaN;

    [HideFromIl2Cpp]
    internal void Bind(RectTransform? nameboard2Rt, RectTransform? achievementsRt)
    {
        _nameboard2Rt = nameboard2Rt;
        _achievementsRt = achievementsRt;
        _lastWrittenNbY = float.NaN;
    }

    private void LateUpdate()
    {
        if (_nameboard2Rt == null || _achievementsRt == null) return;

        float currentNbY = _nameboard2Rt.anchoredPosition.y;
        if (!float.IsNaN(_lastWrittenNbY) && Mathf.Approximately(currentNbY, _lastWrittenNbY))
            return;

        // Keep Nameboard2 and AchievementsEnter higher at the start of Enter.anim so Nameboard2 stays off-screen until dropping in
        float extraUp = Mathf.InverseLerp(95f, 220f, currentNbY) * 80f;

        _achievementsRt.anchoredPosition = new Vector2(-315f, currentNbY - 6.3f + extraUp);

        float shiftedNbY = currentNbY - 48f + extraUp;
        _nameboard2Rt.anchoredPosition = new Vector2(_nameboard2Rt.anchoredPosition.x, shiftedNbY);
        _lastWrittenNbY = shiftedNbY;
    }
}

[HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Start))]
public static class MainMenuStartPatch
{
    private static void Postfix(MainMenu __instance)
    {
        try
        {
            if (__instance == null) return;

            AchievementLocalization.DetectLanguage(__instance.gameObject);
            AchievementUIRegistry.RegisterAll();
            AchievementAssetLoader.EnsureLoaded();
            AchievementManifest.EnsureLoaded();
            AchievementUIRegistry.GetGameFont();

            if (__instance.gameObject.name.Contains("travel", StringComparison.OrdinalIgnoreCase))
            {
                var existing = AchievementUIRegistry.FindDeep(__instance.transform, "AchievementsEnter");
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            var nameboard2 = AchievementUIRegistry.FindDeep(__instance.transform, "Nameboard2");
            var parent = nameboard2 != null && nameboard2.parent != null
                ? nameboard2.parent
                : (__instance.GardenEnter != null
                    ? __instance.GardenEnter.transform.parent
                    : __instance.transform);

            if (parent.Find("AchievementsEnter") != null)
                return;

            var normalSprite = AchievementAssetLoader.LoadEmbeddedPngSprite("BringBackAchievements.Assets.ach_btn_normal.png");
            var hoverSprite = AchievementAssetLoader.LoadEmbeddedPngSprite("BringBackAchievements.Assets.ach_btn_hover.png");

            var btnObj = new GameObject("AchievementsEnter");
            btnObj.layer = 5;
            btnObj.transform.SetParent(parent, false);
            if (nameboard2 != null)
            {
                btnObj.transform.SetSiblingIndex(nameboard2.GetSiblingIndex());
            }

            // Disable UGUI raycastTarget on decorative siblings that can overlap the right side of AchievementsEnter
            string[] nonBlockingNames = { "Nameboard", "Nameboard2", "Playername", "Leaves", "cloud", "cloud2", "Water", "Endoflame", "beach", "Logo", "UpdateInfo", "Perform" };
            foreach (string decName in nonBlockingNames)
            {
                var decTf = AchievementUIRegistry.FindDeep(__instance.transform, decName);
                if (decTf == null) continue;
                foreach (var g in decTf.GetComponentsInChildren<Graphic>(true))
                {
                    if (g != null) g.raycastTarget = false;
                }
            }

            var cg = btnObj.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            cg.ignoreParentGroups = true;

            var rt = btnObj.AddComponent<RectTransform>();
            var nbRt = nameboard2 != null ? nameboard2.GetComponent<RectTransform>() : null;
            if (nbRt != null)
            {
                rt.anchorMin = nbRt.anchorMin;
                rt.anchorMax = nbRt.anchorMax;
                rt.pivot = nbRt.pivot;
                rt.anchoredPosition = new Vector2(-315f, nbRt.anchoredPosition.y - 6.3f);
            }
            else
            {
                rt.anchorMin = new Vector2(0.25f, 0.5f);
                rt.anchorMax = new Vector2(0.25f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-315f, 80f);
            }

            rt.localScale = new Vector3(1.38f, 1.38f, 1.38f);

            if (normalSprite != null)
                rt.sizeDelta = new Vector2(normalSprite.rect.width * 0.72f, normalSprite.rect.height * 0.72f);
            else
                rt.sizeDelta = new Vector2(200f, 52f);

            var img = btnObj.AddComponent<Image>();
            img.raycastTarget = true;
            if (normalSprite != null)
            {
                img.sprite = normalSprite;
                img.preserveAspect = true;
            }
            else
            {
                img.color = new Color(0.22f, 0.16f, 0.10f, 0.92f);
            }

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            if (normalSprite != null && hoverSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                var state = btn.spriteState;
                state.highlightedSprite = hoverSprite;
                state.pressedSprite = hoverSprite;
                state.selectedSprite = hoverSprite;
                btn.spriteState = state;
            }
            else
            {
                btn.transition = Selectable.Transition.ColorTint;
            }

            btn.onClick.AddListener((UnityEngine.Events.UnityAction)(() =>
            {
                AchievementUIRegistry.OpenMenu();
            }));

            var trigger = btnObj.AddComponent<EventTrigger>();
            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ =>
            {
                try { GameAPP.PlaySound(27, 0.5f, 1f); } catch { }
            }));
            trigger.triggers.Add(enterEntry);

            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener((UnityEngine.Events.UnityAction<BaseEventData>)(_ =>
            {
                try { GameAPP.PlaySound(28, 0.5f, 1f); } catch { }
            }));
            trigger.triggers.Add(downEntry);

            var animHook = btnObj.AddComponent<MainMenuNameboardAnimator>();
            animHook.Bind(nbRt, rt);
        }
        catch (Exception ex)
        {
            Core.LogError($"MainMenuStartPatch error: {ex}");
        }
    }
}
