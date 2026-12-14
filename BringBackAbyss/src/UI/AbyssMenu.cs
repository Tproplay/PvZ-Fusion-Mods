using System;
using System.Collections.Generic;
using BringBackAbyss.Data;
using BringBackAbyss.Systems;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.UI;

public class AbyssMenu : MonoBehaviour
{
    public AbyssMenu(IntPtr ptr) : base(ptr) { }

    internal static AbyssMenu? Instance { get; private set; }

    private readonly List<AbyssLevelEnter> entrances = new();
    private TextMeshProUGUI? levelInfoMain;
    private TextMeshProUGUI? levelInfoShadow;
    private Image? levelInfoBackground;
    public int currentSelectLevel = 1;

    private void Awake()
    {
        Instance = this;
        BindChildren();

        int maxLevel = AbyssSaveManager.Current.arrivedAbyssLevel;
        if (maxLevel < 1) maxLevel = 1;
        if (maxLevel > 30) maxLevel = 30;
        currentSelectLevel = maxLevel;

        SetLevel(currentSelectLevel);
        UpdateLevelInfo(currentSelectLevel);
    }

    [HideFromIl2Cpp]
    private void BindButton(string childName, Action onClick, string? enLabel = null, string? zhLabel = null, bool playHoverSound = true)
    {
        AbyssUIRegistry.BindDeep(transform, childName, onClick, enLabel, zhLabel, playHoverSound);
    }

    private void BindChildren()
    {
        entrances.Clear();

        string titleText = AbyssLocalization.T("Abyss Challenge S1", "深渊挑战 S1赛季");
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, titleText);
        var titleShadow = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (titleShadow != null)
            AbyssLocalization.SetAllTexts(titleShadow, titleText);

        levelInfoMain = AbyssUIRegistry.FindDeep(transform, "text_main")?.GetComponent<TextMeshProUGUI>();
        levelInfoShadow = AbyssUIRegistry.FindDeep(transform, "text_shadow")?.GetComponent<TextMeshProUGUI>();
        levelInfoBackground = AbyssUIRegistry.FindDeep(transform, "BackgroundImage")?.Find("Mask")?.Find("Background")?.GetComponent<Image>();

        BindButton("Next", MoveNext);
        BindButton("Last", MovePre);
        BindButton("StartBattle", () => EnterMenu("AbyssMenu2"), "Start Challenge", "前往挑战");
        BindButton("GoToStore", () => EnterMenu("AbyssStoreMenu"), "Abyss Shop", "前往商店");
        BindButton("LevelUpPlant", () => EnterMenu("AbyssDevelopMenu"), "Upgrade Plants", "培养植物");
        BindButton("Goback", BackToMainMenu, "Back", "返回菜单", playHoverSound: false);
        BindButton("Reset", () => EnterMenu("AbyssCheckReset"), "Reset", "重置进度", playHoverSound: false);

        var grids = AbyssUIRegistry.FindDeep(transform, "Grids");
        if (grids != null)
        {
            for (int i = 0; i < grids.childCount; i++)
            {
                var child = grids.GetChild(i);
                var img = child.GetComponent<Image>();
                if (img != null) img.raycastTarget = true;
                if (child.GetComponent<Button>() == null)
                    child.gameObject.AddComponent<Button>();

                var enter = child.GetComponent<AbyssLevelEnter>() ?? child.gameObject.AddComponent<AbyssLevelEnter>();
                entrances.Add(enter);
            }
        }
    }

    public void SetLevel(int level)
    {
        if (level < 1) return;
        int clamped = Math.Min(level, 30);

        if (entrances.Count > 0)
        {
            if (entrances.Count < clamped)
            {
                for (int i = 0; i < entrances.Count; i++)
                    entrances[i].SetLevel((clamped - entrances.Count) + 1 + i, this);
            }
            else
            {
                for (int i = 0; i < entrances.Count; i++)
                    entrances[i].SetLevel(i + 1, this);
            }

            int arrived = AbyssSaveManager.Current.arrivedAbyssLevel;
            foreach (var enter in entrances)
            {
                enter.available = enter.level <= arrived;
                if (enter.arrow != null)
                    enter.arrow.SetActive(enter.level == currentSelectLevel);
            }
        }
    }

    public void UpdateLevelInfo(int level)
    {
        var scene = AbyssManager.GetS1SceneType(level);
        string sceneName = AbyssManager.GetSceneName(scene);
        int waves = AbyssManager.GetS1MaxWave(level);
        int dmgRed = (level - 1) / 5;
        string env = AbyssManager.Instance.EnvironmentDescription.TryGetValue(level, out var desc)
            ? desc
            : AbyssLocalization.T("None", "无");

        string text = AbyssLocalization.T(
            $"Level {level}\nScene: {sceneName}\nWaves: {waves}\nSpecial: {env}\nDamage Reduction: {dmgRed}",
            $"第{level}关\n场景：{sceneName}\n总波数：{waves}波\n特殊环境：{env}\n减伤强度：{dmgRed}");

        if (levelInfoMain != null) levelInfoMain.text = text;
        if (levelInfoShadow != null) levelInfoShadow.text = text;

        var previewSprite = GetScenePreviewSprite(scene);
        if (levelInfoBackground != null && previewSprite != null)
        {
            levelInfoBackground.sprite = previewSprite;
            levelInfoBackground.color = Color.white;
        }
    }

    private static readonly Dictionary<SceneType, Sprite> _scenePreviewCache = new();

    internal static Sprite? GetScenePreviewSprite(SceneType scene)
    {
        if (_scenePreviewCache.TryGetValue(scene, out var cached) && cached != null)
            return cached;

        string path = scene switch
        {
            SceneType.Day => "ui/background/Day",
            SceneType.Night => "ui/background/Night",
            SceneType.Pool => "ui/background/Pool",
            SceneType.NightPool => "ui/background/NightPool",
            SceneType.Roof => "ui/background/Roof",
            SceneType.NightRoof => "ui/background/NightRoof_6",
            SceneType.Snow => "ui/background/Snow",
            SceneType.LavaBeach => "ui/background/Beach",
            SceneType.ReversalPool => "ui/background/Pool",
            SceneType.BigPool => "ui/background/Pool",
            SceneType.Roof_Pool => "ui/background/Roof_6",
            _ => "ui/background/Day"
        };

        var s = Resources.Load<Sprite>(path);
        if (s == null)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex != null)
                s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        if (s != null)
        {
            _scenePreviewCache[scene] = s;
            return s;
        }

        return null;
    }

    [HideFromIl2Cpp]
    public void SelectLevel(AbyssLevelEnter enter)
    {
        if (enter == null || !enter.available) return;
        currentSelectLevel = enter.level;
        SetLevel(currentSelectLevel);
        UpdateLevelInfo(currentSelectLevel);
    }

    public void MoveNext()
    {
        int max = Math.Min(30, AbyssSaveManager.Current.arrivedAbyssLevel);
        if (currentSelectLevel < max)
        {
            currentSelectLevel++;
            SetLevel(currentSelectLevel);
            UpdateLevelInfo(currentSelectLevel);
        }
    }

    public void MovePre()
    {
        if (currentSelectLevel > 1)
        {
            currentSelectLevel--;
            SetLevel(currentSelectLevel);
            UpdateLevelInfo(currentSelectLevel);
        }
    }

    public void ResetProgress()
    {
        AbyssManager.Instance.ResetProgress();
        currentSelectLevel = 1;
        SetLevel(1);
        UpdateLevelInfo(1);
    }

    public void EnterMenu(string prefabName)
    {
        var go = AbyssUIRegistry.OpenMenu(prefabName);
        if (go != null && prefabName == "AbyssMenu2")
        {
            var menu2 = go.GetComponent<AbyssMenu2>();
            if (menu2 != null)
                menu2.level = currentSelectLevel;
        }
    }

    public void BackToMainMenu()
    {
        AbyssUIRegistry.CloseTopMenu();
    }
}
