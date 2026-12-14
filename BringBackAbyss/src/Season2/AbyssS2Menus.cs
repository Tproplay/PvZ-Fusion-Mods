using System;
using System.Collections.Generic;
using System.Linq;
using BringBackAbyss.Data;
using BringBackAbyss.UI;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.Season2;

public class AbyssS2Menu : MonoBehaviour
{
    public AbyssS2Menu(IntPtr ptr) : base(ptr) { }

    internal static AbyssS2Menu? Instance { get; private set; }

    private bool _initialized;
    private int _currentSelectLevel = 1;
    private TextMeshProUGUI? _levelInfoMain;
    private TextMeshProUGUI? _levelInfoShadow;
    private Image? _levelInfoBg;
    private TextMeshProUGUI? _maxLevelText;
    private TextMeshProUGUI? _checkPointText;
    private readonly List<Transform> _entrances = new();

    [HideFromIl2Cpp]
    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Instance = this;

        string titleText = AbyssLocalization.T("Abyss Challenge S2", "深渊挑战 S2赛季");
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null) AbyssLocalization.SetAllTexts(title, titleText);
        var titleShadow = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (titleShadow != null) AbyssLocalization.SetAllTexts(titleShadow, titleText);

        var bgFrameTransform = AbyssUIRegistry.FindDeep(transform, "BackgroundImage");
        var bgFrameImg = bgFrameTransform?.GetComponent<Image>();
        if (bgFrameImg != null && bgFrameImg.sprite == null)
        {
            var s1Prefab = BringBackAbyss.Systems.AbyssAssetLoader.LoadPrefab("AbyssMenu");
            var s1Frame = s1Prefab != null ? AbyssUIRegistry.FindDeep(s1Prefab.transform, "BackgroundImage")?.GetComponent<Image>() : null;
            if (s1Frame != null && s1Frame.sprite != null)
            {
                bgFrameImg.sprite = s1Frame.sprite;
                bgFrameImg.color = s1Frame.color;
            }
        }

        _levelInfoMain = AbyssUIRegistry.FindDeep(transform, "text_main")?.GetComponent<TextMeshProUGUI>();
        _levelInfoShadow = AbyssUIRegistry.FindDeep(transform, "text_shadow")?.GetComponent<TextMeshProUGUI>();
        _levelInfoBg = bgFrameTransform?.Find("Mask")?.Find("Background")?.GetComponent<Image>();
        _maxLevelText = AbyssUIRegistry.FindDeep(transform, "MaxLevel")?.GetComponent<TextMeshProUGUI>();
        _checkPointText = AbyssUIRegistry.FindDeep(transform, "CheckPoint")?.GetComponent<TextMeshProUGUI>();

        Bind("Next", MoveNext);
        Bind("Last", MovePre);
        Bind("StartBattle", EnterGame, "Start Challenge", "前往挑战");
        Bind("EnterGame", EnterGame, "Start Challenge", "前往挑战");
        Bind("GoToStore", () => AbyssS2UI.OpenMenu("AbyssStoreMenu"), "Abyss Shop", "前往商店");
        Bind("LevelUpPlant", () => AbyssS2UI.OpenMenu("AbyssBuffMenu"), "View Buffs", "查看词条");
        Bind("Buff", () => AbyssS2UI.OpenMenu("AbyssBuffMenu"), "Buffs", "词条管理");
        Bind("BuffAlmanac", () => AbyssS2UI.OpenMenu("AbyssBuffAlmanac"), "Buff Almanac", "词条图鉴");
        Bind("Help", () => AbyssS2UI.OpenMenu("AbyssHelpMenu"), "Help", "帮助");
        Bind("Reset", () => AbyssS2UI.OpenMenu("AbyssCheckReset"), "Reset", "重置进度", playHoverSound: false);
        Bind("Goback", AbyssS2UI.CloseTopMenu, "Back", "返回", playHoverSound: false);

        var grids = AbyssUIRegistry.FindDeep(transform, "Grids");
        if (grids != null)
        {
            _entrances.Clear();
            for (int i = 0; i < grids.childCount; i++)
            {
                var child = grids.GetChild(i);
                if (child == null) continue;
                _entrances.Add(child);
                int idx = i;
                AbyssUIRegistry.BindDeep(grids, child.name, () => SelectOffset(idx), null, null, playHoverSound: false, clickSoundId: 29);
            }
        }

        _currentSelectLevel = Math.Clamp(AbyssS2SaveManager.Current.arrivedLevel, 1, 30);
        RefreshUI();
    }

    [HideFromIl2Cpp]
    private void Bind(string name, Action onClick, string? en = null, string? zh = null, bool playHoverSound = true)
    {
        AbyssUIRegistry.BindDeep(transform, name, onClick, en, zh, playHoverSound);
    }

    private void SelectOffset(int idx)
    {
        int baseLvl = Math.Max(1, _currentSelectLevel - 1);
        int chosen = Math.Clamp(baseLvl + idx, 1, AbyssS2SaveManager.Current.arrivedLevel);
        _currentSelectLevel = chosen;
        RefreshUI();
    }

    public void MoveNext()
    {
        if (_currentSelectLevel < AbyssS2SaveManager.Current.arrivedLevel)
        {
            _currentSelectLevel++;
            RefreshUI();
        }
    }

    public void MovePre()
    {
        if (_currentSelectLevel > 1)
        {
            _currentSelectLevel--;
            RefreshUI();
        }
    }

    public void EnterGame()
    {
        AbyssS2Manager.EnterFloor(_currentSelectLevel, AbyssS2HardMode.Default);
    }

    public void ResetProgress()
    {
        AbyssS2Manager.ResetProgress();
        _currentSelectLevel = 1;
        RefreshUI();
    }

    private void RefreshUI()
    {
        var save = AbyssS2SaveManager.Current;
        if (_maxLevelText != null)
            _maxLevelText.text = AbyssLocalization.T($"Max Level: {save.arrivedLevel}", $"最高关卡：{save.arrivedLevel}");
        if (_checkPointText != null)
            _checkPointText.text = AbyssLocalization.T($"Checkpoint: Level {AbyssS2Manager.CheckPoint}", $"存档点：第{AbyssS2Manager.CheckPoint}关");

        var scene = AbyssS2Manager.GetSceneType(_currentSelectLevel);
        var bgSprite = AbyssMenu.GetScenePreviewSprite(scene);
        if (_levelInfoBg != null && bgSprite != null)
        {
            _levelInfoBg.sprite = bgSprite;
            _levelInfoBg.color = Color.white;
        }

        var envs = AbyssS2Manager.GetEnvironments(_currentSelectLevel);
        string envText = string.Join(", ", envs.Select(e => AbyssS2BuffDatabase.GetEnvironmentName(e, AbyssLocalization.IsEnglish)));
        string info = AbyssLocalization.T(
            $"Level {_currentSelectLevel}\nScene: {scene}\nWaves: {AbyssS2Manager.GetMaxWave(_currentSelectLevel)}\nSpecial: {envText}",
            $"第{_currentSelectLevel}关\n场景：{scene}\n波数：{AbyssS2Manager.GetMaxWave(_currentSelectLevel)}\n词缀：{envText}");

        if (_levelInfoMain != null) _levelInfoMain.text = info;
        if (_levelInfoShadow != null) _levelInfoShadow.text = info;

        int baseLvl = Math.Max(1, _currentSelectLevel - 1);
        for (int i = 0; i < _entrances.Count; i++)
        {
            int lvl = baseLvl + i;
            var card = _entrances[i];
            bool visible = lvl <= 30;
            card.gameObject.SetActive(visible);
            if (!visible) continue;

            var label = AbyssUIRegistry.FindDeep(card, "LevelName")?.GetComponent<TextMeshProUGUI>()
                ?? card.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = AbyssLocalization.T($"Level {lvl}", $"第{lvl}关");

            var arr = card.Find("Arr");
            if (arr != null)
                arr.gameObject.SetActive(lvl == _currentSelectLevel);

            var cardScene = AbyssS2Manager.GetSceneType(lvl);
            var preview = AbyssMenu.GetScenePreviewSprite(cardScene);
            if (preview != null)
            {
                var imgs = card.GetComponentsInChildren<Image>(true);
                if (imgs != null && imgs.Length > 1 && imgs[1] != null)
                {
                    imgs[1].sprite = preview;
                    imgs[1].color = Color.white;
                }
            }
        }
    }
}

public class AbyssS2BuffMenu : MonoBehaviour
{
    public AbyssS2BuffMenu(IntPtr ptr) : base(ptr) { }

    private bool _almanac;
    private TextMeshProUGUI? _titleText;
    private TextMeshProUGUI? _descText;
    private TextMeshProUGUI? _favText;
    private Transform? _gridHead;

    [HideFromIl2Cpp]
    public void Initialize(bool isAlmanac)
    {
        _almanac = isAlmanac;
        _titleText = AbyssUIRegistry.FindDeep(transform, "BuffTitle")?.GetComponent<TextMeshProUGUI>();
        _descText = AbyssUIRegistry.FindDeep(transform, "BuffDescription")?.GetComponent<TextMeshProUGUI>();
        _favText = AbyssUIRegistry.FindDeep(transform, "FavoriteText")?.GetComponent<TextMeshProUGUI>();
        _gridHead = AbyssUIRegistry.FindDeep(transform, "Content") ?? AbyssUIRegistry.FindDeep(transform, "Grids");

        AbyssUIRegistry.BindDeep(transform, "Goback", AbyssS2UI.CloseTopMenu, "Back", "返回", playHoverSound: false);
        AbyssUIRegistry.BindDeep(transform, "Close", AbyssS2UI.CloseTopMenu, "Back", "返回", playHoverSound: false);
        RefreshGrid();
    }

    private void RefreshGrid()
    {
        if (_favText != null)
        {
            string fav = AbyssS2BuffDatabase.GetTypeName(AbyssS2SaveManager.Current.favoriteType, AbyssLocalization.IsEnglish);
            _favText.text = AbyssLocalization.T($"Favorite: {fav}", $"偏好流派：{fav}");
        }

        if (_gridHead == null) return;
        for (int i = _gridHead.childCount - 1; i >= 0; i--)
            Destroy(_gridHead.GetChild(i).gameObject);

        IEnumerable<AbyssS2Buff> buffs = _almanac
            ? Enum.GetValues(typeof(AbyssS2Buff)).Cast<AbyssS2Buff>()
            : AbyssS2SaveManager.Current.buffs.Keys;

        foreach (var b in buffs)
        {
            var win = AbyssS2AssetLoader.InstantiateUI("BuffWindow", _gridHead);
            if (win == null) continue;
            var info = AbyssS2BuffDatabase.GetInfo(b);
            var tmp = win.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = info.Name;
            AbyssUIRegistry.BindDeep(win.transform, win.name, () =>
            {
                if (_titleText != null) _titleText.text = info.Name;
                if (_descText != null) _descText.text = info.GetFormattedIntroduce();
            }, null, null, playHoverSound: false, clickSoundId: 29);
        }
    }
}

public class AbyssS2SelectBuffMenu : MonoBehaviour
{
    public AbyssS2SelectBuffMenu(IntPtr ptr) : base(ptr) { }

    private int _refreshes = 3;
    private readonly List<AbyssS2Buff> _choices = new();

    [HideFromIl2Cpp]
    public void Initialize()
    {
        AbyssUIRegistry.BindDeep(transform, "Refresh", RefreshChoices, "Refresh", "刷新");
        AbyssUIRegistry.BindDeep(transform, "Goback", AbyssS2UI.CloseTopMenu, "Back", "返回", playHoverSound: false);
        RefreshChoices();
    }

    private void RefreshChoices()
    {
        if (_refreshes <= 0) return;
        _refreshes--;
        _choices.Clear();
        var pool = AbyssS2Manager.GetBuffPool();
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            _choices.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        string[] names = { "Window", "Window_1", "Window_2" };
        for (int i = 0; i < names.Length && i < _choices.Count; i++)
        {
            var tf = AbyssUIRegistry.FindDeep(transform, names[i]);
            if (tf == null) continue;
            var b = _choices[i];
            var info = AbyssS2BuffDatabase.GetInfo(b);
            AbyssLocalization.SetAllTexts(tf, $"{info.Name}\n{info.GetFormattedIntroduce()}");
            AbyssUIRegistry.BindDeep(transform, names[i], () =>
            {
                AbyssS2Manager.AddBuff(b);
                AbyssS2UI.CloseTopMenu();
            });
        }
    }
}

public class AbyssS2StoreMenu : MonoBehaviour
{
    public AbyssS2StoreMenu(IntPtr ptr) : base(ptr) { }

    private TextMeshProUGUI? _moneyText;

    [HideFromIl2Cpp]
    public void Initialize()
    {
        _moneyText = AbyssUIRegistry.FindDeep(transform, "Money")?.GetComponent<TextMeshProUGUI>()
            ?? AbyssUIRegistry.FindDeep(transform, "YourMoney")?.GetComponent<TextMeshProUGUI>();
        AbyssUIRegistry.BindDeep(transform, "Goback", AbyssS2UI.CloseTopMenu, "Back", "返回", playHoverSound: false);
        if (_moneyText != null)
            _moneyText.text = AbyssLocalization.T($"Plant Food: {AbyssS2SaveManager.Current.money}", $"叶绿素：{AbyssS2SaveManager.Current.money}");
    }
}

public class AbyssS2CheckResetMenu : MonoBehaviour
{
    public AbyssS2CheckResetMenu(IntPtr ptr) : base(ptr) { }

    [HideFromIl2Cpp]
    public void Initialize()
    {
        AbyssUIRegistry.BindDeep(transform, "Image", Confirm, "Confirm", "确定", false, 28);
        AbyssUIRegistry.BindDeep(transform, "Image2", AbyssS2UI.CloseTopMenu, "Cancel", "取消", false, 28);
    }

    public void Confirm()
    {
        AbyssS2Menu.Instance?.ResetProgress();
        AbyssS2UI.CloseTopMenu();
    }
}

public class AbyssS2HelpMenu : MonoBehaviour
{
    public AbyssS2HelpMenu(IntPtr ptr) : base(ptr) { }

    [HideFromIl2Cpp]
    public void Initialize()
    {
        AbyssUIRegistry.BindDeep(transform, "Image", AbyssS2UI.CloseTopMenu, "Close", "关闭", false, 28);
        AbyssUIRegistry.BindDeep(transform, "Goback", AbyssS2UI.CloseTopMenu, "Back", "返回", false, 28);
    }
}
