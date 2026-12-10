using System;
using System.Collections.Generic;
using BringBackAbyss.Data;
using UnityEngine;

namespace BringBackAbyss.Systems;

public class AbyssManager
{
    private class Timer
    {
        public float Interval;
        public float RemainingTime;
        public Action<Board> Action;

        public Timer(float interval, Action<Board> action, bool startImmediately)
        {
            Interval = interval;
            Action = action;
            RemainingTime = startImmediately ? 0f : interval;
        }

        public void Update(Board board, float deltaTime)
        {
            RemainingTime -= deltaTime;
            if (RemainingTime <= 0f)
            {
                RemainingTime = Interval;
                Action?.Invoke(board);
            }
        }
    }

    private static AbyssManager? _instance;
    public static AbyssManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new AbyssManager();
                _instance.LoadFromSave();
            }
            return _instance;
        }
    }

    // Active run state
    public bool IsInOldAbyss { get; set; }
    public int CurrentLevel { get; set; } = 1;

    // Buff & stat fields
    public int currentBuffCount;
    public float damage;
    public float stealHealth;
    public float strikeRate;
    public float strikeDmg;
    public float attackSpeed;
    public float gloveSpeed;
    public float cardSpeed;
    public int recoverCount;
    public float moreHealth;
    public int superPlantCount;
    public int ultiPlantCount;
    public int maxPlantCount;
    public int extraSun;
    public int cardLessCost;
    public float damage_lostHealth;
    public float defence_loseHealth;
    public float hammerSpeed;
    public int money = 2000;
    public int refreshCount = 5;

    public Dictionary<AbyssBuff, int> currentBuffs = new();
    public Dictionary<AbyssBuff, int> currentBuffInBag = new();
    public Dictionary<PlantType, int> plantLevels = new();
    public AbyssStatistic abyssStatistic;
    public List<AbyssBuff> buffs = new();
    public bool[] buffsSold = new bool[3];
    public AbyssHardMode hardMode = AbyssHardMode.Normal;

    private readonly List<Timer> _timers = new();

    public readonly Dictionary<int, string> EnvironmentDescription = new()
    {
        { 1, "Fast Zombie Spawns" },
        { 2, "Fast Zombies" },
        { 3, "Extra Zombie HP" },
        { 4, "Strong Damage Reduction" },
        { 5, "Massive Zombie Waves" },
        { 6, "Fast Spawns, Fast Zombies" },
        { 7, "Extra Zombie HP, Strong Zombies" },
        { 8, "Bungee Blitz, Plant Injury" },
        { 9, "Plant Zombies, Zombie Meteor" },
        { 10, "None" },
        { 11, "Seeing Stars, Fast Spawns" },
        { 12, "Scaredy's Dream, Extra Zombie HP" },
        { 13, "Zombie Rush, Massive Waves" },
        { 14, "Air Raid, Zombie Meteor" },
        { 15, "Bungee Blitz, Zomboss's Revenge" },
        { 16, "Super Random Mode, Plant Injury" },
        { 17, "Ghost Plants, Zombie Meteor" },
        { 18, "Strong Damage Reduction, Fast Zombies" },
        { 19, "Overwhelming Force, Strong Zombies" },
        { 20, "Indestructible, Extra Zombie HP" },
        { 21, "Fast Spawns, Massive Waves" },
        { 22, "Zombie Split, Plant Injury" },
        { 23, "Zombie Regeneration, Zombie Revive" },
        { 24, "Seed Rain, Zombie Meteor" },
        { 25, "Gravity Anomaly, Strong Zombies" },
        { 26, "Super Conveyor, Extra Zombie HP, Strong Zombies" },
        { 27, "Ghost Plants, Zombie Rush, Strong Damage Reduction" },
        { 28, "None" },
        { 29, "None" },
        { 30, "None" }
    };

    private const float ConstDamage = 0.25f;
    private const float ConstAttackSpeed = 0.25f;
    private const float ConstMoreHealth = 0.3f;
    private const int ConstRecoverPer15s = 300;
    private const float ConstStrikeRate = 0.1f;
    private const float ConstStrikeDmg = 0.7f;
    private const float ConstDamageLostHealth = 0.3f;
    private const float ConstDefenceLostHealth = 0.06f;
    private const float ConstGloveSpeed = 0.3f;
    private const float ConstHammerSpeed = 0.3f;
    private const float ConstCardSpeed = 0.3f;
    private const int ConstCardLessCost = 10;
    private const int ConstExtraStartSun = 150;
    private const int ConstMoreSuperPlant = 5;
    private const int ConstMoreUltiPlant = 1;
    private const int ConstMorePlantCount = 10;

    public int MaxBuffCount => AbyssSaveManager.Current.arrivedAbyssLevel + 5;

    public static SceneType GetS1SceneType(int level)
    {
        return ((level - 1) % 10) switch
        {
            0 => SceneType.Day,
            1 => SceneType.Night,
            2 => SceneType.Pool,
            3 => SceneType.NightPool,
            4 => SceneType.Roof,
            5 => SceneType.NightRoof,
            6 => SceneType.Day_6,
            7 => SceneType.Night_6,
            8 => SceneType.Travel_roof_dusk,
            9 => SceneType.Travel_roof_night,
            _ => SceneType.Day
        };
    }

    public static int GetS1MaxWave(int level)
    {
        return ((level - 1) % 10) switch
        {
            4 or 5 or 6 => 30,
            7 or 8 or 9 => 40,
            _ => 20
        };
    }

    public static string GetSceneName(SceneType scene)
    {
        return scene switch
        {
            SceneType.Day => AbyssLocalization.T("Day", "白天"),
            SceneType.Night => AbyssLocalization.T("Night", "黑夜"),
            SceneType.Pool => AbyssLocalization.T("Pool", "泳池"),
            SceneType.NightPool => AbyssLocalization.T("Fog", "浓雾"),
            SceneType.Roof => AbyssLocalization.T("Roof", "屋顶"),
            SceneType.NightRoof => AbyssLocalization.T("Moon Roof", "月夜屋顶"),
            SceneType.Day_6 => AbyssLocalization.T("6-Row Day", "六行白天"),
            SceneType.Night_6 => AbyssLocalization.T("6-Row Night", "六行黑夜"),
            SceneType.Travel_roof_dusk => AbyssLocalization.T("Dusk Roof", "黄昏屋顶"),
            SceneType.Travel_roof_night => AbyssLocalization.T("Odyssey Night Roof", "旅行月夜屋顶"),
            _ => scene.ToString()
        };
    }

    private AbyssManager()
    {
        foreach (AbyssBuff buff in Enum.GetValues(typeof(AbyssBuff)))
        {
            currentBuffs[buff] = 0;
            currentBuffInBag[buff] = 0;
        }
    }

    public void LoadFromSave()
    {
        AbyssSaveManager.Load();
        var save = AbyssSaveManager.Current;
        money = save.money;
        refreshCount = save.refreshCount;
        hardMode = save.hardMode;
        ListToDic(save.abyssDatas, false);
        ListToDic(save.abyssBagDatas, true);
        ListToDicLevel(save.abyssPlantLevels);
        buffs = save.shopBuffs != null ? new List<AbyssBuff>(save.shopBuffs) : new List<AbyssBuff>();
        buffsSold = save.shopBuffsSold != null && save.shopBuffsSold.Length == 3
            ? (bool[])save.shopBuffsSold.Clone()
            : new bool[3];
        UpdateStatistics(null);
    }

    public void ResetProgress()
    {
        money = 2000;
        refreshCount = 5;
        currentBuffCount = 0;
        foreach (AbyssBuff buff in Enum.GetValues(typeof(AbyssBuff)))
        {
            currentBuffs[buff] = 0;
            currentBuffInBag[buff] = 0;
        }
        plantLevels.Clear();
        buffs.Clear();
        buffsSold = new bool[3];
        AbyssSaveManager.Current.arrivedAbyssLevel = 1;
        UpdateStatistics(null);
        AbyssSaveManager.Save();
    }

    public void UpdateStatistics(TextMeshProUGUI? statistics)
    {
        damage_lostHealth = currentBuffs[AbyssBuff.狂战士I] * ConstDamageLostHealth;
        defence_loseHealth = currentBuffs[AbyssBuff.狂战士II] * ConstDefenceLostHealth;
        extraSun = currentBuffs[AbyssBuff.整装待发] * ConstExtraStartSun;
        damage = currentBuffs[AbyssBuff.强力打击] * ConstDamage;

        strikeRate = (currentBuffs[AbyssBuff.精准打击] + currentBuffs[AbyssBuff.残暴之力]) * ConstStrikeRate;
        if (strikeRate > 0.6f) strikeRate = 0.6f;

        strikeDmg = (currentBuffs[AbyssBuff.致命暴击] + currentBuffs[AbyssBuff.残暴之力]) * ConstStrikeDmg;
        strikeDmg += currentBuffs[AbyssBuff.力量宝石III] * strikeRate * 3f;

        attackSpeed = (currentBuffs[AbyssBuff.极速连射] + currentBuffs[AbyssBuff.高级投资]) * ConstAttackSpeed;
        gloveSpeed = (currentBuffs[AbyssBuff.极速战备] + currentBuffs[AbyssBuff.高级战备]) * ConstGloveSpeed;

        cardSpeed = currentBuffs[AbyssBuff.全息制冷] * ConstCardSpeed;
        if (cardSpeed > 1.5f) cardSpeed = 1.5f;

        cardLessCost = currentBuffs[AbyssBuff.精打细算] * ConstCardLessCost;
        recoverCount = (currentBuffs[AbyssBuff.再生之力] + currentBuffs[AbyssBuff.生生不息]) * ConstRecoverPer15s;
        moreHealth = (currentBuffs[AbyssBuff.光合作用] + currentBuffs[AbyssBuff.生生不息]) * ConstMoreHealth;
        superPlantCount = (currentBuffs[AbyssBuff.超级之力] + currentBuffs[AbyssBuff.高级密植]) * ConstMoreSuperPlant;
        ultiPlantCount = (currentBuffs[AbyssBuff.究极之力] + currentBuffs[AbyssBuff.高级密植]) * ConstMoreUltiPlant;
        maxPlantCount = (currentBuffs[AbyssBuff.合理密植] + currentBuffs[AbyssBuff.高级密植] + 3) * ConstMorePlantCount;
        hammerSpeed = (currentBuffs[AbyssBuff.锤锤乐] + currentBuffs[AbyssBuff.高级战备]) * ConstHammerSpeed;

        // Gem synergies
        damage += (currentBuffs[AbyssBuff.生命宝石] * 0.3f * recoverCount) / 150f;
        damage += (currentBuffs[AbyssBuff.速度宝石] * 0.15f * attackSpeed) / 0.1f;
        damage += (currentBuffs[AbyssBuff.力量宝石I] * 0.45f * strikeRate) / 0.1f;
        damage += currentBuffs[AbyssBuff.力量宝石II] * 0.25f * strikeDmg;
        cardLessCost += (currentBuffs[AbyssBuff.整装待发] / 2) * currentBuffs[AbyssBuff.阳光宝石] * 5;

        if (statistics != null)
        {
            statistics.text =
                $"DMG Boost:\n{damage * 100f:F0}%\n" +
                $"Crit Chance:\n{strikeRate * 100f:F0}% (Max: 60%)\n" +
                $"Crit DMG:\n{strikeDmg * 100f:F0}%\n" +
                $"Attack Speed Boost:\n{attackSpeed * 100f:F0}%\n" +
                $"Glove Cooldown Reduction:\n{gloveSpeed * 100f:F0}%\n" +
                $"Hammer Cooldown Reduction:\n{hammerSpeed * 100f:F0}%\n" +
                $"Plant Cooldown Reduction:\n{cardSpeed * 100f:F0}% (Max: 150%)\n" +
                $"Extra Sun: {extraSun}\n" +
                $"Plant Discount: {cardLessCost} Sun\n" +
                $"HP Regen: {recoverCount}/15 Seconds\n" +
                $"HP Bonus: {moreHealth * 100f:F0}%\n" +
                $"Advanced Fusions Available:\n{superPlantCount}\n" +
                $"Odyssey Fusions Available:\n{ultiPlantCount}\n" +
                $"Plant Limit:\n{maxPlantCount}";
        }
    }

    public float GetBasicDamageAdder(PlantType thePlantType)
    {
        float mult = 0f;
        if (plantLevels.TryGetValue(thePlantType, out int lvl))
        {
            mult = lvl switch
            {
                1 => 1.5f,
                2 => 3.0f,
                3 => 5.0f,
                _ => 0f
            };
        }

        if (Lawnf.IsUltiPlant(thePlantType))
            mult *= 0.2f;
        else if (Lawnf.IsSuperPlant(thePlantType))
            mult *= 0.5f;

        return mult + 1f;
    }

    public void ReinforcePlant(Plant plant)
    {
        if (plant == null) return;

        // Ensure damageAdder is initialized before ModifyDamage (CreatePlant.SetPlant runs before Plant.Start)
        if (plant.damageAdder != null)
        {
            float levelMult = GetBasicDamageAdder(plant.thePlantType) - 1f;
            float dmg = damage + levelMult;
            if (Math.Abs(dmg) > 0.0001f)
            {
                plant.ModifyDamage(PlantDamageAdder.AbyssBuff, dmg, false, new Il2CppSystem.Nullable<float>());
            }
        }

        if (moreHealth > 0f && plant.healthAdder != null)
            plant.ModifyHealth(PlantHealthAdder.Level, moreHealth, false);

        if (attackSpeed > 0f && plant.speedAdder != null)
            plant.ModifySpeed(PlantSpeedAdder.Self, attackSpeed);
    }

    public void LevelSettings(Board board, int level)
    {
        _timers.Clear();
        if (board == null) return;

        var tag = board.boardTag;
        tag.enableAllTravelPlant = true;
        board.theSun += extraSun;
        abyssStatistic = default;

        switch (hardMode)
        {
            case AbyssHardMode.Normal:
                break;
            case AbyssHardMode.Hard:
                board.zombieDefenseMultiplier = 0.25f;
                break;
            case AbyssHardMode.Extreme:
                board.zombieDefenseMultiplier = 0.25f;
                break;
        }

        if (board.config != null)
            board.config.zombieHealthMultiplier = (level - 1) / 10 + 1;

        if (recoverCount > 0)
        {
            AddTimer(15f, PlantRecover, false);
        }

        switch (level)
        {
            case 1:
                FastAppear(board);
                break;
            case 2:
                FastZombie(board);
                break;
            case 3:
                ZombieMoreHealth(board);
                break;
            case 4:
                ZombieDefence(board);
                break;
            case 5:
                MoreZombie(board);
                break;
            case 6:
                FastAppear(board);
                FastZombie(board);
                break;
            case 7:
                ZombieMoreHealth(board);
                ZombieMoreDamage(board);
                break;
            case 8:
                tag.bungiBattle = true;
                PlantInjury();
                break;
            case 9:
            case 14:
                ZombieStar();
                break;
            case 11:
                tag.isLookStar = true;
                FastAppear(board);
                break;
            case 12:
                tag.isScaredyDream = true;
                ZombieMoreHealth(board);
                break;
            case 13:
                tag.fastZombie = true;
                MoreZombie(board);
                break;
            case 15:
                tag.bungiBattle = true;
                tag.isBoss2 = true;
                break;
            case 16:
                tag.isSuperRandom = true;
                tag.fullStrike = true;
                PlantInjury();
                break;
            case 17:
                GhostPlant(board);
                ZombieStar();
                break;
            case 18:
                FastZombie(board);
                ZombieDefence(board);
                break;
            case 19:
                tag.isColumn = true;
                ZombieMoreDamage(board);
                break;
            case 20:
                tag.isIndestructible = true;
                ZombieMoreHealth(board);
                break;
            case 21:
                FastAppear(board);
                MoreZombie(board);
                break;
            case 22:
                tag.zombieSplit = true;
                PlantInjury();
                break;
            case 23:
                float recInterval = hardMode switch
                {
                    AbyssHardMode.Normal => 15f,
                    AbyssHardMode.Hard => 10f,
                    _ => 5f
                };
                AddTimer(recInterval, ZombieRecover, false);
                tag.zombieRevive = true;
                break;
            case 24:
                tag.isSeedRain = true;
                ZombieStar();
                break;
            case 25:
                tag.isHugeGravity = true;
                ZombieMoreDamage(board);
                break;
            case 26:
                tag.isSuperRandom = true;
                tag.isConvey = true;
                ZombieMoreHealth(board);
                ZombieMoreDamage(board);
                break;
            case 27:
                GhostPlant(board);
                tag.fastZombie = true;
                ZombieDefence(board);
                break;
        }
        board.boardTag = tag;
    }

    private void FastAppear(Board board)
    {
        if (board.config == null) return;
        switch (hardMode)
        {
            case AbyssHardMode.Normal:
                board.config.firstWaveArrivedTimer = 9f;
                board.config.waveInterval = 20f;
                break;
            case AbyssHardMode.Hard:
                board.config.firstWaveArrivedTimer = 6f;
                board.config.waveInterval = 10f;
                break;
            case AbyssHardMode.Extreme:
                board.config.firstWaveArrivedTimer = 3f;
                board.config.waveInterval = 5f;
                break;
        }
    }

    private void FastZombie(Board board)
    {
        if (board.config == null) return;
        board.config.zombieSpeedMultiplier = hardMode switch
        {
            AbyssHardMode.Normal => 1.5f,
            AbyssHardMode.Hard => 3f,
            _ => 5f
        };
    }

    private void ZombieMoreHealth(Board board)
    {
        if (board.config == null) return;
        board.config.zombieHealthMultiplier *= hardMode switch
        {
            AbyssHardMode.Normal => 1.5f,
            AbyssHardMode.Hard => 3f,
            _ => 4f
        };
    }

    private void ZombieDefence(Board board)
    {
        board.zombieDefenseMultiplier *= hardMode switch
        {
            AbyssHardMode.Normal => 0.75f,
            AbyssHardMode.Hard => 0.5f,
            _ => 0.1f
        };
    }

    private void MoreZombie(Board board)
    {
        if (board.config == null) return;
        board.config.zombieCountMultiplier = hardMode switch
        {
            AbyssHardMode.Normal => 2.5f,
            AbyssHardMode.Hard => 5f,
            _ => 7.5f
        };
    }

    private void ZombieMoreDamage(Board board)
    {
        if (board.config == null) return;
        board.config.zombieDamageMultiplier = hardMode switch
        {
            AbyssHardMode.Normal => 5f,
            AbyssHardMode.Hard => 10f,
            _ => 20f
        };
    }

    private void GhostPlant(Board board)
    {
        if (CreatePlant.Instance == null || board == null) return;
        CreatePlant.Instance.SetPlant(5, 1, (PlantType)1070, null, default, true, false, null, null);
        CreatePlant.Instance.SetPlant(5, board.rowNum - 2, (PlantType)1070, null, default, true, false, null, null);
    }

    private void ZombieStar()
    {
        float interval = hardMode switch
        {
            AbyssHardMode.Normal => 5f,
            AbyssHardMode.Hard => 3f,
            _ => 1f
        };
        AddTimer(interval, SetZombieStar, false);
    }

    private void PlantInjury()
    {
        float interval = hardMode switch
        {
            AbyssHardMode.Normal => 4f,
            AbyssHardMode.Hard => 2.5f,
            _ => 1.5f
        };
        AddTimer(interval, Injury, false);
    }

    private void PlantRecover(Board board)
    {
        if (board == null) return;
        var plants = board.GetComponentsInChildren<Plant>();
        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            if (plant != null)
                plant.Recover(recoverCount);
        }
    }

    private void ZombieRecover(Board board)
    {
        if (board == null || board.zombieArray == null) return;
        foreach (var zombie in board.zombieArray)
        {
            if (zombie == null) continue;
            if (zombie.theHealth > 0) zombie.theHealth = zombie.theMaxHealth;
            if (zombie.theFirstArmorHealth > 0) zombie.theFirstArmorHealth = zombie.theFirstArmorMaxHealth;
            if (zombie.theSecondArmorHealth > 0) zombie.theSecondArmorHealth = zombie.theSecondArmorMaxHealth;
        }
    }

    private void Injury(Board board)
    {
        if (board == null) return;
        var plants = board.GetComponentsInChildren<Plant>();
        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            if (plant != null && plant.thePlantHealth > 0)
            {
                plant.TakeDamage((int)(plant.thePlantMaxHealth * 0.1), null);
                plant.FlashOnce();
            }
        }
    }

    private void SetZombieStar(Board board)
    {
        if (board == null || GameAPP.resourcesManager == null || GameAPP.resourcesManager.particlePrefabs == null) return;
        if (GameAPP.resourcesManager.particlePrefabs.TryGetValue((ParticleType)10, out var prefab) && prefab != null)
            UnityEngine.Object.Instantiate(prefab, board.transform);
    }

    public void AbyssUpdate(Board board)
    {
        if (!IsInOldAbyss || board == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < _timers.Count; i++)
        {
            _timers[i].Update(board, dt);
        }
    }

    private void AddTimer(float interval, Action<Board> action, bool startImmediately = true)
    {
        _timers.Add(new Timer(interval, action, startImmediately));
    }

    public void GetBuff(AbyssBuff buffType)
    {
        currentBuffCount++;
        currentBuffs[buffType] = currentBuffs.GetValueOrDefault(buffType) + 1;
        UpdateStatistics(null);
        AbyssSaveManager.Save();
    }

    public void RemoveBuff(AbyssBuff buffType, bool inBag)
    {
        if (inBag)
        {
            if (currentBuffInBag.TryGetValue(buffType, out int c) && c > 0)
                currentBuffInBag[buffType] = c - 1;
        }
        else
        {
            if (currentBuffs.TryGetValue(buffType, out int c) && c > 0)
            {
                currentBuffs[buffType] = c - 1;
                currentBuffCount--;
            }
        }
        UpdateStatistics(null);
        AbyssSaveManager.Save();
    }

    public void MoveFromBag(AbyssBuff buffType)
    {
        if (currentBuffCount >= MaxBuffCount) return;
        if (currentBuffInBag.TryGetValue(buffType, out int c) && c > 0)
        {
            currentBuffInBag[buffType] = c - 1;
            currentBuffs[buffType] = currentBuffs.GetValueOrDefault(buffType) + 1;
            currentBuffCount++;
            UpdateStatistics(null);
            AbyssSaveManager.Save();
        }
    }

    public void MoveToBag(AbyssBuff buffType)
    {
        if (currentBuffs.TryGetValue(buffType, out int c) && c > 0)
        {
            currentBuffs[buffType] = c - 1;
            currentBuffCount--;
            currentBuffInBag[buffType] = currentBuffInBag.GetValueOrDefault(buffType) + 1;
            UpdateStatistics(null);
            AbyssSaveManager.Save();
        }
    }

    public void ListToDic(List<AbyssData>? list, bool bag)
    {
        var dict = bag ? currentBuffInBag : currentBuffs;
        foreach (AbyssBuff b in Enum.GetValues(typeof(AbyssBuff)))
            dict[b] = 0;

        if (!bag) currentBuffCount = 0;
        if (list == null) return;

        foreach (var item in list)
        {
            dict[item.theBuffType] = item.count;
            if (!bag) currentBuffCount += item.count;
        }
    }

    public List<AbyssData> DicToList(bool bag)
    {
        var dict = bag ? currentBuffInBag : currentBuffs;
        var list = new List<AbyssData>();
        foreach (var kv in dict)
        {
            if (kv.Value > 0)
                list.Add(new AbyssData { theBuffType = kv.Key, count = kv.Value });
        }
        return list;
    }

    public void ListToDicLevel(List<OldAbyssPlantLevel>? list)
    {
        plantLevels.Clear();
        if (list == null) return;
        foreach (var item in list)
            plantLevels[item.thePlantType] = item.level;
    }

    public List<OldAbyssPlantLevel> DicToListLevel()
    {
        var list = new List<OldAbyssPlantLevel>();
        foreach (var kv in plantLevels)
        {
            if (kv.Value > 0)
                list.Add(new OldAbyssPlantLevel { thePlantType = kv.Key, level = kv.Value });
        }
        return list;
    }
}
