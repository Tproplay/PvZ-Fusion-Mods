using System;
using System.Collections.Generic;
using BringBackAbyss.Data;
using BringBackAbyss.Systems;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace BringBackAbyss.UI;

public class AbyssMenu2 : MonoBehaviour
{
    public AbyssMenu2(IntPtr ptr) : base(ptr) { }

    internal static AbyssMenu2? Instance { get; private set; }

    public int level = 1;
    private readonly List<AbyssBuffButton> buffButtons = new();
    private TextMeshProUGUI? refreshText;
    private TextMeshProUGUI? moneyText;
    private TextMeshProUGUI? statisticsText;
    private TextMeshProUGUI? buffCountText;
    private Transform? buffIconHead;

    private void Awake()
    {
        Instance = this;
        BindChildren();
    }

    private void Start()
    {
        var mgr = AbyssManager.Instance;
        if (mgr.buffs.Count == 0)
            UpdateBuff(false);
        else
            RestoreShopButtons();

        UpdateIcons();
        RefreshHeaderTexts();
    }

    [HideFromIl2Cpp]
    private void BindButton(string childName, Action onClick, string? enLabel = null, string? zhLabel = null, bool playHoverSound = true, int clickSoundId = 29)
    {
        AbyssUIRegistry.BindDeep(transform, childName, onClick, enLabel, zhLabel, playHoverSound, clickSoundId);
    }

    private void BindChildren()
    {
        buffButtons.Clear();

        string titleText = AbyssLocalization.T("Choose your buff", "选择你的词条");
        var title = AbyssUIRegistry.FindDeep(transform, "Name");
        if (title != null)
            AbyssLocalization.SetAllTexts(title, titleText);
        var titleShadow = AbyssUIRegistry.FindDeep(transform, "Shadow");
        if (titleShadow != null)
            AbyssLocalization.SetAllTexts(titleShadow, titleText);

        refreshText = AbyssUIRegistry.FindDeep(transform, "RefreshText")?.GetComponent<TextMeshProUGUI>();
        moneyText = AbyssUIRegistry.FindDeep(transform, "Money")?.GetComponent<TextMeshProUGUI>();
        statisticsText = AbyssUIRegistry.FindDeep(transform, "BuffText")?.GetComponent<TextMeshProUGUI>();
        buffCountText = AbyssUIRegistry.FindDeep(transform, "BuffCountText")?.GetComponent<TextMeshProUGUI>();
        buffIconHead = AbyssUIRegistry.FindDeep(transform, "Buffs");

        if (refreshText != null) refreshText.raycastTarget = false;
        if (moneyText != null) moneyText.raycastTarget = false;
        if (statisticsText != null) statisticsText.raycastTarget = false;
        if (buffCountText != null) buffCountText.raycastTarget = false;

        BindButton("Goback", AbyssUIRegistry.CloseTopMenu, "Back", "返回", playHoverSound: false, clickSoundId: 29);
        BindButton("Help", ShowHelp, "Help", "帮助", playHoverSound: true, clickSoundId: 29);
        BindButton("Bag", ShowBag, "Bag", "背包", playHoverSound: true, clickSoundId: 29);
        BindButton("StartBattle", EnterGame, "Start Battle", "开始战斗");
        BindButton("Refresh", () => UpdateBuff(true));

        string[] buffObjNames = { "AbyssBuffObject", "AbyssBuffObject_1", "AbyssBuffObject_2" };
        for (int i = 0; i < buffObjNames.Length; i++)
        {
            var obj = AbyssUIRegistry.FindDeep(transform, buffObjNames[i]);
            if (obj == null) continue;

            foreach (var g in obj.GetComponentsInChildren<Graphic>(true))
            {
                if (g != null) g.raycastTarget = false;
            }

            var bb = obj.GetComponent<AbyssBuffButton>() ?? obj.gameObject.AddComponent<AbyssBuffButton>();
            bb.index = i;
            bb.BindFromParent(obj);

            var buyTf = AbyssUIRegistry.FindDeep(obj, "Buy");
            if (buyTf != null)
            {
                buyTf.SetAsLastSibling();
                var img = buyTf.GetComponent<Image>();
                if (img != null) img.raycastTarget = true;
                var uiBtn = buyTf.GetComponent<UIButton>();
                if (uiBtn != null) UnityEngine.Object.Destroy(uiBtn);
                foreach (var col in buyTf.GetComponents<Collider2D>())
                {
                    if (col != null) UnityEngine.Object.Destroy(col);
                }
                var btn = buyTf.GetComponent<Button>() ?? buyTf.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.transition = Selectable.Transition.ColorTint;
                btn.colors = new ColorBlock
                {
                    normalColor = Color.white,
                    highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f),
                    pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f),
                    selectedColor = Color.white,
                    disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.08f
                };
                btn.interactable = true;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener((Action)(() => BuyBuff(bb)));

                AbyssLocalization.SetAllTexts(buyTf, AbyssLocalization.T("Buy", "购买"));
            }

            buffButtons.Add(bb);
        }
    }

    private void RefreshHeaderTexts()
    {
        var mgr = AbyssManager.Instance;
        if (moneyText != null)
            moneyText.text = AbyssLocalization.T($"Plant Food: {mgr.money}", $"当前叶绿素：{mgr.money}");
        if (refreshText != null)
            refreshText.text = AbyssLocalization.T($"Refreshes left: {mgr.refreshCount}", $"剩余刷新次数：{mgr.refreshCount}");
        if (buffCountText != null)
            buffCountText.text = AbyssLocalization.T($"Buffs: {mgr.currentBuffCount}/{mgr.MaxBuffCount}", $"词条数：{mgr.currentBuffCount}/{mgr.MaxBuffCount}");
        mgr.UpdateStatistics(statisticsText);
    }

    private void RestoreShopButtons()
    {
        var mgr = AbyssManager.Instance;
        for (int i = 0; i < buffButtons.Count && i < mgr.buffs.Count; i++)
        {
            bool sold = i < mgr.buffsSold.Length && mgr.buffsSold[i];
            buffButtons[i].SetType(mgr.buffs[i], sold);
        }
    }

    public void UpdateIcons()
    {
        if (buffIconHead == null) return;

        for (int i = buffIconHead.childCount - 1; i >= 0; i--)
            Destroy(buffIconHead.GetChild(i).gameObject);

        foreach (var kv in AbyssManager.Instance.currentBuffs)
        {
            if (kv.Value <= 0) continue;
            var iconGo = AbyssAssetLoader.InstantiateUI("BuffIcon", buffIconHead);
            if (iconGo == null) continue;
            AbyssUIRegistry.ApplyGameFont(iconGo);
            var icon = iconGo.GetComponent<AbyssBuffIcon>() ?? iconGo.AddComponent<AbyssBuffIcon>();
            icon.Init(kv.Key, kv.Value, false);
        }

        RefreshHeaderTexts();
    }

    [HideFromIl2Cpp]
    public void BuyBuff(AbyssBuffButton button)
    {
        var mgr = AbyssManager.Instance;
        if (button == null || button.sold) return;
        if (mgr.money < button.cost || mgr.currentBuffCount >= mgr.MaxBuffCount)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            return;
        }

        if (button.index >= 0 && button.index < mgr.buffsSold.Length)
            mgr.buffsSold[button.index] = true;

        button.SetSold();
        mgr.money -= button.cost;
        mgr.GetBuff(button.theBuffType);
        GameAPP.PlaySound(29, 0.5f, 1f);
        UpdateIcons();
    }

    public void UpdateBuff(bool cost = true)
    {
        var mgr = AbyssManager.Instance;
        if (cost)
        {
            if (mgr.refreshCount <= 0)
            {
                GameAPP.PlaySound(26, 0.5f, 1f);
                return;
            }
            mgr.refreshCount--;
        }

        var pool = new List<AbyssBuff>();
        foreach (AbyssBuff b in Enum.GetValues(typeof(AbyssBuff)))
            pool.Add(b);

        UniqueCheck(pool, AbyssBuff.合理投资);
        UniqueCheck(pool, AbyssBuff.零元购);
        UniqueCheck(pool, AbyssBuff.无限火力);
        UniqueCheck(pool, AbyssBuff.高级投资);

        int arrived = AbyssSaveManager.Current.arrivedAbyssLevel;
        if (arrived < 6)
        {
            pool.Remove(AbyssBuff.超级之力);
            pool.Remove(AbyssBuff.速度宝石);
            pool.Remove(AbyssBuff.生命宝石);
            pool.Remove(AbyssBuff.阳光宝石);
        }
        if (arrived < 11)
        {
            pool.Remove(AbyssBuff.究极之力);
            pool.Remove(AbyssBuff.高级投资);
            pool.Remove(AbyssBuff.力量宝石I);
        }
        if (arrived < 16)
        {
            pool.Remove(AbyssBuff.残暴之力);
            pool.Remove(AbyssBuff.生生不息);
            pool.Remove(AbyssBuff.力量宝石II);
        }
        if (arrived < 21)
        {
            pool.Remove(AbyssBuff.无限火力);
            pool.Remove(AbyssBuff.力量宝石III);
        }
        if (arrived < 26)
        {
            pool.Remove(AbyssBuff.高级密植);
            pool.Remove(AbyssBuff.高级战备);
        }

        mgr.buffs.Clear();
        mgr.buffsSold = new bool[3];

        for (int i = 0; i < buffButtons.Count && pool.Count > 0; i++)
        {
            int r = UnityEngine.Random.Range(0, pool.Count);
            var chosen = pool[r];
            pool.RemoveAt(r);
            mgr.buffs.Add(chosen);
            buffButtons[i].SetType(chosen, false);
        }

        RefreshHeaderTexts();
        AbyssSaveManager.Save();
    }

    [HideFromIl2Cpp]
    private void UniqueCheck(List<AbyssBuff> pool, AbyssBuff buff)
    {
        var mgr = AbyssManager.Instance;
        if (mgr.currentBuffs.GetValueOrDefault(buff) > 0 || mgr.currentBuffInBag.GetValueOrDefault(buff) > 0)
            pool.Remove(buff);
    }

    public void EnterGame()
    {
        var go = AbyssUIRegistry.OpenMenu("AbyssSelectDifficulty");
        if (go != null)
        {
            var sel = go.GetComponent<AbyssSelectDifficultyMenu>();
            if (sel != null) sel.level = level;
        }
    }

    public void ShowHelp() => AbyssUIRegistry.OpenMenu("AbyssHelpMenu");
    public void ShowBag() => AbyssUIRegistry.OpenMenu("AbyssBagMenu");
}
