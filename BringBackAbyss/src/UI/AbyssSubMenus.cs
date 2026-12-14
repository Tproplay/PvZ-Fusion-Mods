using System;
using System.Collections.Generic;
using BringBackAbyss.Systems;
using BringBackAbyss.Data;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.UI;

public class AbyssLevelEnter : MonoBehaviour
{
    public AbyssLevelEnter(IntPtr ptr) : base(ptr) { }

    internal AbyssMenu? abyssMenu;
    private TextMeshProUGUI? levelName;
    public int level;
    public bool available;
    internal GameObject? arrow;

    private void Awake()
    {
        levelName = transform.Find("LevelName")?.GetComponent<TextMeshProUGUI>()
            ?? GetComponentInChildren<TextMeshProUGUI>(true);
        arrow = transform.Find("Arr")?.gameObject ?? transform.Find("Arrow")?.gameObject;
        var img = GetComponent<Image>();
        if (img != null) img.raycastTarget = true;

        var btn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener((Action)(() => abyssMenu?.SelectLevel(this)));
    }

    [HideFromIl2Cpp]
    public void SetLevel(int lvl, AbyssMenu menu)
    {
        level = lvl;
        abyssMenu = menu;
        if (levelName != null)
            levelName.text = AbyssLocalization.T($"Level {lvl}", $"第{lvl}关");

        var scene = AbyssManager.GetS1SceneType(lvl);
        var previewSprite = AbyssMenu.GetScenePreviewSprite(scene);
        if (previewSprite != null)
        {
            var imgs = GetComponentsInChildren<Image>(true);
            if (imgs != null && imgs.Length > 1 && imgs[1] != null)
            {
                imgs[1].sprite = previewSprite;
                imgs[1].color = Color.white;
            }
        }
    }
}

public class AbyssBuffButton : MonoBehaviour
{
    public AbyssBuffButton(IntPtr ptr) : base(ptr) { }

    internal AbyssBuff theBuffType;
    public int cost;
    private TextMeshProUGUI? description;
    public bool sold;
    public int index;

    private void Awake()
    {
        description = AbyssUIRegistry.FindDeep(transform, "description")?.GetComponent<TextMeshProUGUI>()
            ?? GetComponentInChildren<TextMeshProUGUI>(true);
    }

    [HideFromIl2Cpp]
    public void BindFromParent(Transform parent)
    {
        description = AbyssUIRegistry.FindDeep(parent, "description")?.GetComponent<TextMeshProUGUI>()
            ?? parent.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    [HideFromIl2Cpp]
    public void SetType(AbyssBuff buffType, bool isSold)
    {
        theBuffType = buffType;
        sold = isSold;
        if (AbyssBuffInfo.Descriptions.TryGetValue(buffType, out var info))
        {
            cost = info.Cost;
            if (description != null)
                description.text = isSold ? "SOLD" : $"{info.Description}\nCost: {info.Cost}";
        }
    }

    public void SetSold()
    {
        sold = true;
        if (description != null)
            description.text = "SOLD";
    }
}

public class AbyssBuffIcon : MonoBehaviour
{
    public AbyssBuffIcon(IntPtr ptr) : base(ptr) { }

    internal AbyssBuff theBuffType;
    public int stackCount;
    public bool inBag;
    private TextMeshProUGUI? countText;
    private TextMeshProUGUI? descriptionText;
    private GameObject? descriptionHead;
    private Image? iconImage;

    [HideFromIl2Cpp]
    public void Init(AbyssBuff buffType, int count, bool isInBag)
    {
        theBuffType = buffType;
        stackCount = count;
        inBag = isInBag;

        var texts = GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var t in texts)
        {
            if (t.name.Contains("Count", StringComparison.OrdinalIgnoreCase)) countText = t;
            else if (t.name.Contains("Desc", StringComparison.OrdinalIgnoreCase)) descriptionText = t;
        }
        descriptionHead = AbyssUIRegistry.FindDeep(transform, "DescriptionHead")?.gameObject
            ?? AbyssUIRegistry.FindDeep(transform, "Description")?.gameObject
            ?? (descriptionText != null && descriptionText.transform.parent != transform
                ? descriptionText.transform.parent.gameObject
                : descriptionText?.gameObject);
        iconImage = AbyssUIRegistry.FindDeep(transform, "Icon")?.GetComponent<Image>()
            ?? GetComponent<Image>();

        if (countText != null)
            countText.text = $"X{count}";
        if (descriptionText != null && AbyssBuffInfo.Descriptions.TryGetValue(buffType, out var info))
            descriptionText.text = info.Description;

        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null) g.raycastTarget = false;
        }

        if (descriptionHead != null)
        {
            var tipCanvas = descriptionHead.GetComponent<Canvas>() ?? descriptionHead.AddComponent<Canvas>();
            tipCanvas.overrideSorting = true;
            tipCanvas.sortingOrder = 50;
            descriptionHead.SetActive(false);
        }

        if (iconImage != null)
        {
            var sprite = AbyssAssetLoader.LoadBuffSprite(buffType);
            if (sprite != null)
            {
                iconImage.sprite = sprite;
                iconImage.color = Color.white;
            }
            else
            {
                BringBackAbyss.Core.LogWarning($"BuffIcon sprite missing for {buffType}");
            }
        }

        var uiBtn = GetComponent<UIButton>();
        if (uiBtn != null) Destroy(uiBtn);
        foreach (var col in GetComponents<Collider2D>())
        {
            if (col != null) Destroy(col);
        }

        var bgImg = AbyssUIRegistry.FindDeep(transform, "Background")?.GetComponent<Image>()
            ?? GetComponent<Image>();
        if (bgImg != null) bgImg.raycastTarget = true;
        var btn = GetComponent<Button>() ?? gameObject.AddComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.transition = Selectable.Transition.ColorTint;
        btn.interactable = true;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener((Action)OnClicked);

        var trigger = GetComponent<UnityEngine.EventSystems.EventTrigger>() ?? gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        trigger.triggers.Clear();

        var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
        };
        enterEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
        {
            if (descriptionHead != null) descriptionHead.SetActive(true);
        }));
        trigger.triggers.Add(enterEntry);

        var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit
        };
        exitEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
        {
            if (descriptionHead != null) descriptionHead.SetActive(false);
        }));
        trigger.triggers.Add(exitEntry);

        var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
        };
        downEntry.callback.AddListener((Action<UnityEngine.EventSystems.BaseEventData>)(_ =>
        {
            GameAPP.PlaySound(29, 0.5f, 1f);
        }));
        trigger.triggers.Add(downEntry);
    }

    private void OnClicked()
    {
        string menuName = inBag ? "AbyssCheckInBag" : "AbyssCheckSellBuff";
        var go = AbyssUIRegistry.OpenMenu(menuName);
        if (go == null) return;

        if (inBag)
        {
            var check = go.GetComponent<AbyssCheckInBag>();
            if (check != null) check.icon = this;
        }
        else
        {
            var check = go.GetComponent<AbyssCheckSellMenu>();
            if (check != null) check.icon = this;
        }
    }
}

public class AbyssBagMenu : MonoBehaviour
{
    public AbyssBagMenu(IntPtr ptr) : base(ptr) { }

    internal static AbyssBagMenu? Instance { get; private set; }
    private Transform? buffIconHead;

    private void Awake()
    {
        Instance = this;
        buffIconHead = transform.Find("Buffs") ?? transform.Find("BuffIcons");

        var title = transform.Find("Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, AbyssLocalization.T("Buff Bag", "词条背包"));

        Bind("Goback", AbyssUIRegistry.CloseTopMenu, "Back", "返回", playHoverSound: false);
        UpdateIcons();
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string? en = null, string? zh = null, bool playHoverSound = true)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound);
    }

    public void UpdateIcons()
    {
        if (buffIconHead == null) return;
        for (int i = buffIconHead.childCount - 1; i >= 0; i--)
            Destroy(buffIconHead.GetChild(i).gameObject);

        foreach (var kv in AbyssManager.Instance.currentBuffInBag)
        {
            if (kv.Value <= 0) continue;
            var iconGo = AbyssAssetLoader.InstantiateUI("BuffIcon", buffIconHead);
            if (iconGo == null) continue;
            AbyssUIRegistry.ApplyGameFont(iconGo);
            var icon = iconGo.GetComponent<AbyssBuffIcon>() ?? iconGo.AddComponent<AbyssBuffIcon>();
            icon.Init(kv.Key, kv.Value, true);
        }
    }
}

public class AbyssCheckInBag : MonoBehaviour
{
    public AbyssCheckInBag(IntPtr ptr) : base(ptr) { }
    internal AbyssBuffIcon? icon;

    private void Awake()
    {
        var prompt = AbyssUIRegistry.FindDeep(transform, "text");
        var prompt1 = AbyssUIRegistry.FindDeep(transform, "text1");
        if (prompt != null) AbyssLocalization.SetAllTexts(prompt, AbyssLocalization.T("Manage Buff", "管理词条"));
        if (prompt1 != null) AbyssLocalization.SetAllTexts(prompt1, AbyssLocalization.T("Equip this buff or sell it?", "装备或出售该词条？"));

        Bind("Image", MoveFromBag, "Equip", "装备");
        Bind("Image2", SellIcon, "Sell (50%)", "出售");
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string en, string zh, bool playHoverSound = false, int clickSoundId = 28)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound, clickSoundId);
    }

    public void SellIcon()
    {
        if (icon != null && AbyssBuffInfo.Descriptions.TryGetValue(icon.theBuffType, out var info))
        {
            AbyssManager.Instance.money += info.Cost / 2;
            AbyssManager.Instance.RemoveBuff(icon.theBuffType, true);
            AbyssBagMenu.Instance?.UpdateIcons();
        }
        AbyssUIRegistry.CloseTopMenu();
    }

    public void MoveFromBag()
    {
        if (icon != null)
        {
            AbyssManager.Instance.MoveFromBag(icon.theBuffType);
            AbyssBagMenu.Instance?.UpdateIcons();
            AbyssMenu2.Instance?.UpdateIcons();
        }
        AbyssUIRegistry.CloseTopMenu();
    }
}

public class AbyssCheckSellMenu : MonoBehaviour
{
    public AbyssCheckSellMenu(IntPtr ptr) : base(ptr) { }
    internal AbyssBuffIcon? icon;

    private void Awake()
    {
        var prompt = AbyssUIRegistry.FindDeep(transform, "text");
        var prompt1 = AbyssUIRegistry.FindDeep(transform, "text1");
        if (prompt != null) AbyssLocalization.SetAllTexts(prompt, AbyssLocalization.T("Manage Buff", "管理词条"));
        if (prompt1 != null) AbyssLocalization.SetAllTexts(prompt1, AbyssLocalization.T("Move to bag or sell it?", "放入背包或出售？"));

        Bind("Image", MoveInBag, "To Bag", "放入背包");
        Bind("Image2", SellIcon, "Sell (50%)", "出售");
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string en, string zh, bool playHoverSound = false, int clickSoundId = 28)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound, clickSoundId);
    }

    public void SellIcon()
    {
        if (icon != null && AbyssBuffInfo.Descriptions.TryGetValue(icon.theBuffType, out var info))
        {
            AbyssManager.Instance.money += info.Cost / 2;
            AbyssManager.Instance.RemoveBuff(icon.theBuffType, false);
            AbyssMenu2.Instance?.UpdateIcons();
        }
        AbyssUIRegistry.CloseTopMenu();
    }

    public void MoveInBag()
    {
        if (icon != null)
        {
            AbyssManager.Instance.MoveToBag(icon.theBuffType);
            AbyssMenu2.Instance?.UpdateIcons();
        }
        AbyssUIRegistry.CloseTopMenu();
    }
}

public class AbyssCheckResetMenu : MonoBehaviour
{
    public AbyssCheckResetMenu(IntPtr ptr) : base(ptr) { }

    private void Awake()
    {
        var prompt = AbyssUIRegistry.FindDeep(transform, "text");
        var prompt1 = AbyssUIRegistry.FindDeep(transform, "text1");
        if (prompt != null) AbyssLocalization.SetAllTexts(prompt, AbyssLocalization.T("Reset Progress?", "重置进度？"));
        if (prompt1 != null) AbyssLocalization.SetAllTexts(prompt1, AbyssLocalization.T("All floors, buffs, and upgrades will be reset!", "确定要重置所有深渊进度吗？"));

        Bind("Image", Check, "Confirm", "确定");
        Bind("Image2", AbyssUIRegistry.CloseTopMenu, "Cancel", "取消");
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string en, string zh, bool playHoverSound = false, int clickSoundId = 28)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound, clickSoundId);
    }

    public void Check()
    {
        AbyssMenu.Instance?.ResetProgress();
        AbyssUIRegistry.CloseTopMenu();
    }
}

public class AbyssHelpMenu : MonoBehaviour
{
    public AbyssHelpMenu(IntPtr ptr) : base(ptr) { }

    private void Awake()
    {
        AbyssUIRegistry.BindDeep(transform, "Image", AbyssUIRegistry.CloseTopMenu, "Close", "关闭");
    }
}

public class AbyssSelectDifficultyMenu : MonoBehaviour
{
    public AbyssSelectDifficultyMenu(IntPtr ptr) : base(ptr) { }
    public int level = 1;

    private void Awake()
    {
        var title = AbyssUIRegistry.FindDeep(transform, "text");
        var title1 = AbyssUIRegistry.FindDeep(transform, "text1");
        if (title != null) AbyssLocalization.SetAllTexts(title, AbyssLocalization.T("Select Difficulty", "选择你要挑战的难度"));
        if (title1 != null) AbyssLocalization.SetAllTexts(title1, AbyssLocalization.T("Select Difficulty", "选择你要挑战的难度"));

        Bind("Image", SelectNormal, "Normal", "普通", false, 28);
        Bind("Image2", SelectHard, "Hard", "困难", false, 28);
        Bind("Image2_1", SelectExtreme, "Extreme", "极限", false, 28);
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string en, string zh, bool playHoverSound = true, int clickSoundId = 29)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound, clickSoundId);
    }

    public void SelectNormal() => StartLevel(AbyssHardMode.Normal);
    public void SelectHard() => StartLevel(AbyssHardMode.Hard);
    public void SelectExtreme() => StartLevel(AbyssHardMode.Extreme);

    [HideFromIl2Cpp]
    private void StartLevel(AbyssHardMode mode)
    {
        AbyssUIRegistry.CloseAll();
        AbyssS1.EnterFloor(level, mode);
    }
}

public class AbyssSettlementMenu : MonoBehaviour
{
    public AbyssSettlementMenu(IntPtr ptr) : base(ptr) { }
    public TextMeshProUGUI? settleInfo;

    private void Awake()
    {
        string title = AbyssLocalization.T("Floor Clear", "关卡结算");
        var nameTf = AbyssUIRegistry.FindDeep(transform, "Name");
        if (nameTf != null) AbyssLocalization.SetAllTexts(nameTf, title);
        var shadowTf = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (shadowTf != null) AbyssLocalization.SetAllTexts(shadowTf, title);

        settleInfo = AbyssUIRegistry.FindDeep(transform, "LoseMower")?.GetComponent<TextMeshProUGUI>()
            ?? GetComponentInChildren<TextMeshProUGUI>(true);
        AbyssUIRegistry.BindDeep(transform, "Goback", Confirm, "Back to Menu", "返回菜单", playHoverSound: false);
    }

    public void InitSettle(int level, float durationSeconds, int killCount, int remainingMowers, bool firstWin)
    {
        var mgr = AbyssManager.Instance;
        int baseUnit = ((level - 1) / 5 + 1) * (Board.Instance != null ? Board.Instance.theMaxWave : 10);
        int baseReward = baseUnit * 5;
        int total = baseReward;

        int mins = (int)durationSeconds / 60;
        int secs = (int)durationSeconds % 60;

        string text = $"Floor {level}\nClear Time: {mins}m {secs}s\nZombies Defeated: {killCount}\nBase Plant Food: {baseReward}\n";

        if (mgr.hardMode == AbyssHardMode.Hard)
        {
            int bonus = baseReward / 2;
            total += bonus;
            text += $"Hard Mode Bonus: {bonus}\n";
        }
        else if (mgr.hardMode == AbyssHardMode.Extreme)
        {
            total = baseUnit * 10;
            text += $"Extreme Mode Bonus: {baseReward}\n";
        }

        if (firstWin)
        {
            int firstBonus = baseUnit * 10;
            int mowerBonus = remainingMowers * 30;
            total += (remainingMowers * 15 + baseReward) * 2;
            text += $"First Clear Bonus: {firstBonus}\nRemaining Mowers ({remainingMowers}): {mowerBonus}\n";
        }
        else
        {
            text += "Not First Clear (No Extra Bonus)\n";
        }

        text += $"Total Plant Food Earned: {total}\n";
        mgr.money += total;

        if (firstWin && AbyssSaveManager.Current.arrivedAbyssLevel <= level && level < 30)
            AbyssSaveManager.Current.arrivedAbyssLevel = level + 1;

        AbyssSaveManager.Save();

        if (settleInfo != null)
            settleInfo.text = text;
    }

    public void Confirm()
    {
        Time.timeScale = 1f;
        GameAPP.theBoardType = LevelType.Nothing;
        AbyssManager.Instance.IsInOldAbyss = false;
        AbyssS1.OpenAbyssMenuOnMainMenu = true;
        AbyssUIRegistry.CloseAll();
        UIMgr.EnterMainMenu();
    }
}

public class AbyssStoreMenu : MonoBehaviour
{
    public AbyssStoreMenu(IntPtr ptr) : base(ptr) { }
    private Transform? moneyRoot;

    private void Awake()
    {
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, AbyssLocalization.T("Abyss Store", "深渊商店"));

        moneyRoot = AbyssUIRegistry.FindDeep(transform, "MoneyText");
        AbyssUIRegistry.BindDeep(transform, "Goback", AbyssUIRegistry.CloseTopMenu, "Back", "返回", playHoverSound: false);

        var page1 = AbyssUIRegistry.FindDeep(transform, "Page1");
        if (page1 != null)
        {
            for (int i = 0; i < page1.childCount; i++)
            {
                var child = page1.GetChild(i);
                if (child == null || child.name == "Nothing") continue;
                var goods = child.GetComponent<AbyssGoods>() ?? child.gameObject.AddComponent<AbyssGoods>();
                goods.Init(child.name);
            }
        }
    }

    private void Update()
    {
        if (moneyRoot != null)
            AbyssLocalization.SetAllTexts(moneyRoot, AbyssLocalization.T($"Current Plant Food: {AbyssManager.Instance.money}", $"当前叶绿素：{AbyssManager.Instance.money}"));
    }
}

public class AbyssGoods : MonoBehaviour
{
    public AbyssGoods(IntPtr ptr) : base(ptr) { }
    public string goodsName = string.Empty;
    public int cost = 100;
    public bool sold;

    public void Init(string name)
    {
        goodsName = name;

        var costTf = AbyssUIRegistry.FindDeep(transform, "Cost_1");
        if (costTf != null)
        {
            var tmp = costTf.GetComponent<TMP_Text>();
            if (tmp != null && int.TryParse(System.Text.RegularExpressions.Regex.Match(tmp.text, @"\d+").Value, out int parsed))
                cost = parsed;
        }

        sold = IsOwned();
        RefreshStatus();

        AbyssUIRegistry.BindDeep(transform, "button_right", Buy, "Buy", "购买");
    }

    private static object? GetLevelCompletion()
    {
        var prop = typeof(GameAPP).GetProperty("LevelCompletion", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        return prop?.GetValue(null);
    }

    private bool IsOwned()
    {
        if (!Enum.TryParse<SkinLevel>(goodsName, out var skin)) return false;
        var lc = GetLevelCompletion();
        if (lc == null) return false;
        var m = lc.GetType().GetMethod("IsCompleted", new[] { typeof(LevelType), typeof(int) });
        return m != null && (bool)(m.Invoke(lc, new object[] { LevelType.SkinLevel, (int)skin }) ?? false);
    }

    private void RefreshStatus()
    {
        var left = AbyssUIRegistry.FindDeep(transform, "button_left");
        if (left != null)
        {
            AbyssLocalization.SetAllTexts(left, sold
                ? AbyssLocalization.T("Owned", "已拥有")
                : AbyssLocalization.T("Not Owned", "未拥有"));
        }
    }

    public void Buy()
    {
        if (sold)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            return;
        }

        var mgr = AbyssManager.Instance;
        if (mgr.money < cost)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            return;
        }

        if (!Enum.TryParse<SkinLevel>(goodsName, out var skin))
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            return;
        }

        mgr.money -= cost;
        var lc = GetLevelCompletion();
        if (lc != null)
        {
            var m = lc.GetType().GetMethod("SetCompleted", new[] { typeof(LevelType), typeof(int), typeof(bool) });
            m?.Invoke(lc, new object[] { LevelType.SkinLevel, (int)skin, true });
        }
        if (SaveInfo.Instance != null)
            SaveInfo.Instance.SavePlayerData();

        sold = true;
        RefreshStatus();
        AbyssSaveManager.Save();
        GameAPP.PlaySound(66, 0.5f, 1f);
    }
}

public class AbyssDevelopCard : MonoBehaviour
{
    public AbyssDevelopCard(IntPtr ptr) : base(ptr) { }
    internal PlantType thePlantType = default;
    internal AbyssDevelopMenu? menu = null;

    public void OnClick()
    {
        GameAPP.PlaySound(19, 0.5f, 1f);
        menu?.SelectPlant(thePlantType);
    }
}

public class AbyssDevelopMenu : MonoBehaviour
{
    public AbyssDevelopMenu(IntPtr ptr) : base(ptr) { }
    internal PlantType selectedType = default;
    private TextMeshProUGUI? upgradeTextInfo;
    private TextMeshProUGUI? currentMoney;
    private TextMeshProUGUI? upgradeCostText;
    private Image? showCardIcon;
    private Transform? pagesRoot;
    private GameObject? showCardObj;
    private readonly List<GameObject> _pages = new();
    private int _currentPage = 0;

    private void Awake()
    {
        string titleText = AbyssLocalization.T("Fusion Laboratory", "融合实验室");
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, titleText);
        var titleShadow = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (titleShadow != null)
            AbyssLocalization.SetAllTexts(titleShadow, titleText);

        currentMoney = AbyssUIRegistry.FindDeep(transform, "CurrentMoney")?.GetComponent<TextMeshProUGUI>();
        upgradeTextInfo = AbyssUIRegistry.FindDeep(transform, "UpgradeInfo")?.GetComponent<TextMeshProUGUI>();
        upgradeCostText = AbyssUIRegistry.FindDeep(transform, "UpgradeCost")?.GetComponent<TextMeshProUGUI>();
        pagesRoot = AbyssUIRegistry.FindDeep(transform, "Pages");
        showCardObj = AbyssUIRegistry.FindDeep(transform, "ShowCard")?.gameObject;
        showCardIcon = AbyssUIRegistry.FindDeep(transform, "ShowCard")?.Find("Icon")?.GetComponent<Image>();

        if (showCardObj != null)
            ApplySeedPacketStyle(showCardObj);

        if (upgradeTextInfo != null)
        {
            upgradeTextInfo.text = AbyssLocalization.T(
                "Upgrade Effects:\n" +
                "• Level 1: 150% Base DMG Boost, 75% Base HP Boost\n" +
                "• Level 2: 300% Base DMG Boost, 150% Base HP Boost\n" +
                "• Level 3: 900% Base DMG Boost, 225% Base HP Boost\n" +
                "• Odyssey Fusions Only Receive 5% Enhancement Efficiency\n" +
                "• Advanced Fusions Only Receive 30% Enhancement Efficiency",
                "升级效果：\n" +
                "• 1级：基础攻击力+150%，基础生命值+75%\n" +
                "• 2级：基础攻击力+300%，基础生命值+150%\n" +
                "• 3级：基础攻击力+900%，基础生命值+225%\n" +
                "• 究极植物仅享受5%强化效果\n" +
                "• 超级植物仅享受30%强化效果");
        }

        Bind("Goback", AbyssUIRegistry.CloseTopMenu, "Return", "返回", playHoverSound: false, clickSoundId: 29);
        Bind("LevelUp", UpgradePlant, "Upgrade", "强化");
        Bind("NextPage", () => ChangePage(1), "Next", "下一页", playHoverSound: false, clickSoundId: 29);
        Bind("LastPage", () => ChangePage(-1), "Previous", "上一页", playHoverSound: false, clickSoundId: 29);

        InitCards();
        UpdateInfo();
    }

    private void OnEnable()
    {
        UpdateInfo();
    }

    private static Sprite? _seedPacketCache;

    [HideFromIl2Cpp]
    private static Sprite? GetSeedPacketSprite()
    {
        if (_seedPacketCache != null) return _seedPacketCache;

        if (GameAPP.resourcesManager != null && GameAPP.resourcesManager.CardBgTypes != null)
        {
            if (GameAPP.resourcesManager.CardBgTypes.TryGetValue(CardBgType.Default, out var def) && def != null)
                return _seedPacketCache = def;
            foreach (var kv in GameAPP.resourcesManager.CardBgTypes)
            {
                if (kv.Value != null) return _seedPacketCache = kv.Value;
            }
        }

        var s = Resources.Load<Sprite>("ui/cards/SeedPacket_Default");
        if (s != null) return _seedPacketCache = s;

        var tex = Resources.Load<Texture2D>("ui/cards/SeedPacket_Default");
        if (tex != null)
            return _seedPacketCache = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));

        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
        {
            if (sp != null && sp.name.IndexOf("SeedPacket_Default", StringComparison.OrdinalIgnoreCase) >= 0)
                return _seedPacketCache = sp;
        }

        foreach (var t2d in Resources.FindObjectsOfTypeAll<Texture2D>())
        {
            if (t2d != null && t2d.name.IndexOf("SeedPacket_Default", StringComparison.OrdinalIgnoreCase) >= 0)
                return _seedPacketCache = Sprite.Create(t2d, new Rect(0f, 0f, t2d.width, t2d.height), new Vector2(0.5f, 0.5f));
        }

        BringBackAbyss.Core.LogWarning("GetSeedPacketSprite: SeedPacket_Default / CardBgType.Default not found!");
        return null;
    }

    [HideFromIl2Cpp]
    private static void ApplySeedPacketStyle(GameObject cardGo)
    {
        var bgImg = cardGo.GetComponent<Image>() ?? cardGo.AddComponent<Image>();
        var packetSprite = GetSeedPacketSprite();
        if (bgImg != null && packetSprite != null)
        {
            bgImg.sprite = packetSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.material = null;
            bgImg.color = Color.white;
            bgImg.preserveAspect = true;
            bgImg.enabled = true;
        }
    }

    [HideFromIl2Cpp]
    private void Bind(string path, Action onClick, string en, string zh, bool playHoverSound = true, int clickSoundId = 29)
    {
        AbyssUIRegistry.BindDeep(transform, path, onClick, en, zh, playHoverSound, clickSoundId);
    }

    private void InitCards()
    {
        _pages.Clear();
        if (pagesRoot == null || GameAPP.resourcesManager == null) return;

        for (int i = pagesRoot.childCount - 1; i >= 0; i--)
            Destroy(pagesRoot.GetChild(i).gameObject);

        // Use ShowCard from AbyssDevelopMenu directly so we never load DevelopCard (avoids missing-script warning)
        var cardTemplate = showCardObj;
        if (cardTemplate == null) return;

        ApplySeedPacketStyle(cardTemplate);

        var allPlants = GameAPP.resourcesManager.allPlants;
        if (allPlants == null || allPlants.Count == 0) return;

        const int cardsPerPage = 50;
        int totalPages = (allPlants.Count - 1) / cardsPerPage + 1;
        int idx = 0;

        for (int p = 0; p < totalPages; p++)
        {
            var pageGo = new GameObject($"page{p + 1}");
            pageGo.layer = 5;
            pageGo.transform.SetParent(pagesRoot, false);

            var rt = pageGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1000f, 700f);

            var grid = pageGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(100f, 140f);
            grid.spacing = Vector2.zero;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;

            for (int c = 0; c < cardsPerPage && idx < allPlants.Count; c++, idx++)
            {
                var pt = allPlants[idx];
                if (selectedType == default)
                    selectedType = pt;

                var cardGo = Instantiate(cardTemplate, pageGo.transform);
                cardGo.name = $"DevelopCard_{pt}";
                cardGo.SetActive(true);

                var cardRt = cardGo.GetComponent<RectTransform>();
                if (cardRt != null)
                    cardRt.localScale = new Vector3(0.9f, 0.9f, 0.9f);

                foreach (var col in cardGo.GetComponents<Collider2D>())
                {
                    if (col != null) Destroy(col);
                }

                var bgImg = cardGo.GetComponent<Image>();
                if (bgImg != null)
                {
                    ApplySeedPacketStyle(cardGo);
                    bgImg.raycastTarget = true;
                }

                var iconImg = cardGo.transform.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    var sprite = GetPlantPreviewSprite(pt);
                    if (sprite != null)
                    {
                        iconImg.sprite = sprite;
                        iconImg.preserveAspect = true;
                        iconImg.color = Color.white;
                    }
                    iconImg.raycastTarget = false;
                }

                var card = cardGo.GetComponent<AbyssDevelopCard>() ?? cardGo.AddComponent<AbyssDevelopCard>();
                card.thePlantType = pt;
                card.menu = this;

                var btn = cardGo.GetComponent<Button>() ?? cardGo.AddComponent<Button>();
                btn.targetGraphic = bgImg;
                btn.transition = Selectable.Transition.ColorTint;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener((Action)card.OnClick);
            }

            pageGo.SetActive(p == 0);
            _pages.Add(pageGo);
        }

        _currentPage = 0;
        SelectPlant(selectedType);
    }

    [HideFromIl2Cpp]
    private static Sprite? GetPlantPreviewSprite(PlantType pt)
    {
        var rm = GameAPP.resourcesManager;
        if (rm == null || rm.plantPreviews == null) return null;
        if (rm.plantPreviews.TryGetValue(pt, out var preview) && preview != null)
        {
            var sr = preview.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null) return sr.sprite;
            var img = preview.GetComponentInChildren<Image>(true);
            if (img != null && img.sprite != null) return img.sprite;
        }
        return null;
    }

    public void ChangePage(int delta)
    {
        if (_pages.Count == 0) return;
        _pages[_currentPage].SetActive(false);
        _currentPage = (_currentPage + delta + _pages.Count) % _pages.Count;
        _pages[_currentPage].SetActive(true);
    }

    [HideFromIl2Cpp]
    public void SelectPlant(PlantType plantType)
    {
        selectedType = plantType;
        if (showCardIcon != null)
        {
            var sprite = GetPlantPreviewSprite(plantType);
            if (sprite != null)
            {
                showCardIcon.sprite = sprite;
                showCardIcon.preserveAspect = true;
                showCardIcon.color = Color.white;
            }
        }
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        if (currentMoney != null)
            currentMoney.text = AbyssLocalization.T($"Current Plant Food: {AbyssManager.Instance.money}", $"当前叶绿素：{AbyssManager.Instance.money}");

        if (upgradeCostText == null) return;

        if (Lawnf.BannedInAbyss(selectedType))
        {
            upgradeCostText.text = AbyssLocalization.T("Banned in Abyss", "该植物在深渊中被禁用");
            return;
        }

        TryGetUpgradeCost(selectedType, out int cost, out int curLvl, out int reqFloor);
        if (curLvl >= 3)
        {
            upgradeCostText.text = AbyssLocalization.T(
                $"Current Level: {curLvl}\n\nMax Level Reached",
                $"当前等级：{curLvl}\n\n当前植物已满级");
        }
        else
        {
            upgradeCostText.text = AbyssLocalization.T(
                $"Current Level: {curLvl}\n\nUpgrade Conditions:\nClear Abyss Level {reqFloor}\n\nUpgrade Cost: {cost}",
                $"当前等级：{curLvl}\n\n升级条件：\n通关深渊第{reqFloor}关\n\n升级消耗：{cost}");
        }
    }

    [HideFromIl2Cpp]
    private bool TryGetUpgradeCost(PlantType plantType, out int cost, out int currentLevel, out int requiredFloor)
    {
        AbyssManager.Instance.plantLevels.TryGetValue(plantType, out currentLevel);
        cost = Lawnf.GetUpgradedPlantCost(plantType, currentLevel + 1);
        requiredFloor = currentLevel * 10 + 5;
        return !Lawnf.BannedInAbyss(plantType)
            && currentLevel < 3
            && AbyssManager.Instance.money >= cost
            && requiredFloor < AbyssSaveManager.Current.arrivedAbyssLevel;
    }

    public void UpgradePlant()
    {
        if (!TryGetUpgradeCost(selectedType, out int cost, out int curLvl, out _))
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            return;
        }

        GameAPP.PlaySound(19, 0.5f, 1f);
        AbyssManager.Instance.plantLevels[selectedType] = curLvl + 1;
        AbyssManager.Instance.money -= cost;
        AbyssSaveManager.Save();
        UpdateInfo();
    }
}
