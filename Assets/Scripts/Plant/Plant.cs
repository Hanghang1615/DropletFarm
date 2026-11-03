using System.Collections;
using System.Collections.Generic;
using System.Data;
using UnityEngine;

public class Plant
{
    public string name;
    /// <summary>
    /// 生长值
    /// </summary>
    public int growthTime;
    /// <summary>
    /// 当前生长值
    /// </summary>
    public int water;
    private int _coin;
    private int _tempCoinBonus = 0;
    private int _relicCoinBonus = 0;
    private int _dailyCoinBonus = 0;

    /// <summary>
    /// 成熟时获得的金币数量（基础值）<br/>
    /// **最低 0，永远不会是负数**：setter 会夹住，所以任何地方直接 `plant.coin -= x` 也不会扣成负的
    /// </summary>
    public int coin
    {
        get { return _coin; }
        set
        {
            int clamped = Mathf.Max(value, 0);
            if (clamped == _coin) return;   //没变化就不通知，避免无意义的重入
            _coin = clamped;
            OnCoinChanged();
        }
    }

    /// <summary>临时金币加成（成熟后清零），最低 0</summary>
    public int tempCoinBonus
    {
        get { return _tempCoinBonus; }
        set
        {
            int clamped = Mathf.Max(value, 0);
            if (clamped == _tempCoinBonus) return;
            _tempCoinBonus = clamped;
            OnCoinChanged();
        }
    }

    /// <summary>
    /// 遗物提供的永久金币加成（不计入 tempCoinBonus，成熟后不会被清零），最低 0
    /// </summary>
    public int relicCoinBonus
    {
        get { return _relicCoinBonus; }
        set
        {
            int clamped = Mathf.Max(value, 0);
            if (clamped == _relicCoinBonus) return;
            _relicCoinBonus = clamped;
            OnCoinChanged();
        }
    }

    /// <summary>
    /// **当天有效**的金币加成：不会在成熟时被清零（和 tempCoinBonus 的区别就在这里），<br/>
    /// 由具体植物（如蛋黄果）在每天开始时自己清零。最低 0
    /// </summary>
    public int dailyCoinBonus
    {
        get { return _dailyCoinBonus; }
        set
        {
            int clamped = Mathf.Max(value, 0);
            if (clamped == _dailyCoinBonus) return;
            _dailyCoinBonus = clamped;
            OnCoinChanged();
        }
    }

    /// <summary>
    /// 金币相关的三个值（coin / tempCoinBonus / relicCoinBonus）任意一个发生变化后调用<br/>
    /// 供子类对「获取金币数变了」做出反应（例如狗尾草：获取金币数降到 0 就枯死）<br/>
    /// **注意**：构造函数里赋值 coin 时就会触发一次，所以重写实现必须能容忍 UI 为 null、自身字段尚未初始化的情况
    /// </summary>
    protected virtual void OnCoinChanged() { }

    /// <summary>
    /// 成熟时获得的金币数量（修正后）<br/>
    /// 各项加成各自已经保底 0，这里再夹一次作为最后防线，保证成熟不会出现负收益
    /// </summary>
    public int Coin => Mathf.Max(coin + tempCoinBonus + relicCoinBonus + dailyCoinBonus, 0);
    /// <summary>
    /// 购买价格
    /// </summary>
    public int price;
    public PlantType type;
    public Rarity rarity;
    public HashSet<SpecialName> SpecialNames = new();

    /// <summary>
    /// 一天以内成长次数
    /// </summary>
    public int MatureCount = 0;

    /// <summary>
    /// 每天每株植物最多成熟多少次（基础值）
    /// </summary>
    public const int BaseMatureLimitPerDay = 30;

    /// <summary>
    /// 遗物「蘑菇潜力」给蘑菇类植物增加的每日成熟上限
    /// </summary>
    public const int MushroomPotentialMatureBonus = 10;

    /// <summary>是否蘑菇类（花草菇果同时带蘑菇标签，也算）</summary>
    public bool IsMushroom => SpecialNames != null && SpecialNames.Contains(SpecialName.Mushroom);

    /// <summary>
    /// 流派标签的显示顺序<br/>
    /// 草排在最前，这样「死亡草 + 花之痴迷」会显示成 (草类;花类)
    /// </summary>
    private static readonly SpecialName[] TribeDisplayOrder =
    {
        SpecialName.Grass,
        SpecialName.Flower,
        SpecialName.Mushroom,
        SpecialName.Fruit,
    };

    /// <summary>
    /// 流派标签文本：单个是「花类」，多个用分号连接「草类;花类」，<br/>
    /// 四个流派全带（花草菇果 / 我全都要）时统一简写成「所有类」；<br/>
    /// 没有流派标签（玉米等）返回空字符串
    /// </summary>
    public string TypeLabel
    {
        get
        {
            if (SpecialNames == null || SpecialNames.Count == 0) return "";

            var parts = new List<string>(TribeDisplayOrder.Length);
            foreach (SpecialName tribe in TribeDisplayOrder)
            {
                if (!SpecialNames.Contains(tribe)) continue;
                parts.Add(TribeName(tribe));
            }

            if (parts.Count == 0) return "";

            //四类全有就简化，否则拼出来太长
            if (parts.Count == TribeDisplayOrder.Length) return "所有类";

            return string.Join(";", parts);
        }
    }

    /// <summary>
    /// 带流派标签的显示名，如「(花类)昙花」「(草类;花类)死亡草」「(所有类)花草菇果」<br/>
    /// 没有标签时就是原名
    /// </summary>
    public string DisplayName
    {
        get
        {
            string label = TypeLabel;
            return string.IsNullOrEmpty(label) ? name : $"({label}){name}";
        }
    }

    /// <summary>把流派枚举转成中文标签</summary>
    private static string TribeName(SpecialName tribe)
    {
        switch (tribe)
        {
            case SpecialName.Flower: return "花类";
            case SpecialName.Grass: return "草类";
            case SpecialName.Mushroom: return "菇类";
            case SpecialName.Fruit: return "果类";
            default: return "";
        }
    }

    /// <summary>
    /// 今日成熟次数上限：默认 <see cref="BaseMatureLimitPerDay"/>；<br/>
    /// 蘑菇类植物在持有遗物「蘑菇潜力」时再 +<see cref="MushroomPotentialMatureBonus"/><br/>
    /// <br/>
    /// **每次现算**，不缓存：卖掉遗物、或植物被变形换了种族（ChangePlant 会换新实例）都立即生效
    /// </summary>
    public int MatureLimitPerDay
    {
        get
        {
            int limit = BaseMatureLimitPerDay;

            if (!IsMushroom) return limit;

            var mp = MainPlaying.Instance;
            if (mp != null && mp.IsRelicOwned(RelicType.MushroomPotential))
            {
                limit += MushroomPotentialMatureBonus;
            }

            return limit;
        }
    }

    /// <summary>今天还有成熟名额吗（没到上限）</summary>
    public bool HasMatureQuota => MatureCount < MatureLimitPerDay;

    /// <summary>今天是否已经用完全部成熟名额（到了就不能再浇水/成熟了）</summary>
    public bool ReachedDailyMatureLimit => !HasMatureQuota;

    /// <summary>
    /// 达到今日成熟上限时附在描述末尾的红字提示
    /// </summary>
    public const string MatureLimitHint = "<color=#FF0000>(已达到每日成熟上限!)</color>";

    virtual public string Description => $"成熟时获得{Coin}金币。";

    /// <summary>
    /// 界面上展示的描述（Tooltip 用）<br/>
    /// = <see cref="Description"/>；今日成熟名额用完后，额外拼上一行红字提示，
    /// 让玩家知道「点了没反应」不是因为卡住，而是今天已经到上限
    /// </summary>
    public string DisplayDescription
    {
        get
        {
            if (!ReachedDailyMatureLimit) return Description;

            return $"{Description}\n{MatureLimitHint}";
        }
    }

    public int x;
    public int y;

    public PlantUICotroller UI;

    public Plant(string name, PlantType type, int growthTime, int coin, int price, int water = 0, Rarity rarity = Rarity.Green)
    {
        this.name = name;
        this.type = type;
        this.growthTime = growthTime;
        this.coin = coin;
        this.price = price;
        this.water = water;
        this.rarity = rarity;
    }

    /// <summary>
    /// 安全地减少成长值：**保证成长值至少为 1**（全项目减少成长值都必须走这里）<br/>
    /// 减少后会检查当前水量是否已达到新的成长值，达到就**立即成熟一次**（成长值变低可能让已有的水"够用"了）<br/>
    /// 返回实际减少量：成长值已经是 1 时返回 0（表示没减）
    /// </summary>
    public int ReduceGrowthTime(int amount)
    {
        if (amount <= 0) return 0;

        int applied = Mathf.Min(amount, growthTime - 1);
        if (applied <= 0) return 0;

        growthTime -= applied;

        //减少成长值后，当前水量可能已经够了 → 成熟一次
        CheckMatureAfterGrowthTimeReduced();

        return applied;
    }

    /// <summary>
    /// 成长值降低后调用：若当前水量已达到（或超过）新的成长值，立即成熟一次<br/>
    /// 成熟会把 water 清零，所以最多只成熟一次
    /// </summary>
    public void CheckMatureAfterGrowthTimeReduced()
    {
        //已经被移除了（如彼岸花/孢子成熟即死）
        if (UI == null) return;

        //已经到今日上限就不再触发（与 WaterOnce 的判定保持一致）
        if (!HasMatureQuota) return;

        if (water < growthTime) return;

        Maturing();
    }

    /// <summary>
    /// 安全地减少基础金币值：**保证不低于 0**（全项目减少金币都建议走这里）<br/>
    /// 返回实际减少量：基础金币已经是 0 时返回 0（表示没减），调用方可据此精确还原
    /// </summary>
    public int ReduceCoin(int amount)
    {
        if (amount <= 0) return 0;

        //coin 的 setter 本身就保底 0，这里再取 Min 是为了得到"实际扣减量"给调用方记账
        int applied = Mathf.Min(amount, coin);
        if (applied <= 0) return 0;

        coin -= applied;
        return applied;
    }

    /// <summary>
    /// 按 x/y 重新读取当前坐标是否与记录一致（供光环类植物判断是否被移动过）
    /// </summary>
    public bool IsAt(int px, int py) => x == px && y == py;

    /// <summary>
    /// 让植物生长1次<br/>
    /// 返回本次是否真的生长了：可能被每日成熟上限拦住，或被订阅 PlantWateredEventArgs 的效果否决（如遗物「汇流」）
    /// </summary>
    /// <param name="isPlayerWater">
    /// 是不是玩家自己浇的水。<b>只有非玩家浇水才会计入报告的「生长排行」</b>
    /// </param>
    /// <param name="source">
    /// 造成这次生长的植物 / 遗物（报告归属用）。玩家浇水、灾难逼迫生长等都传 null
    /// </param>
    virtual public bool WaterOnce(bool isPlayerWater, object source = null)
    {
        //已经从场上移除了（销毁时 UI 会被置空）：浇水队列里可能还留着它，直接忽略
        if (UI == null) return false;

        if (!HasMatureQuota)
        {
            UI.UpdateInfos();
            return false;
        }

        //生长前事件：订阅者可以把 CanWater 置 false，否决这次生长
        PlantWateredEventArgs e = new() { plant = this, isPlayerWater = isPlayerWater };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        //被否决，或订阅者顺手把植物弄死了（Destroy 会把 UI 置空）
        if (!e.CanWater || UI == null) return false;

        water++;
        UI.SummonWaterNumber(1);

        //图鉴报告：非玩家浇水 + 有明确源头，才计入「生长排行」
        if (!isPlayerWater && source != null) GameStats.AddGrowth(source, this);

        //生长成功事件（在判定成熟前发布，成熟的那一次也算一次生长）
        PlantGrewEventArgs grewEvent = new() { plant = this, isPlayerWater = isPlayerWater };
        MainPlaying.Instance.eventAggregator.Publish(ref grewEvent);

        //订阅者可能把植物弄死了（Destroy 会把 UI 置空），先确认还活着
        if (UI == null) return true;

        if (water >= growthTime)
        {
            //这一下是「生长凑满」触发的成熟，不算「直接成熟」，所以不传 source
            Maturing();
        }
        else
        {
            UI.UpdateInfos();
        }

        return true;
    }

    virtual public void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;
        GainCoin(Coin);
        UI.SummonCoinNumber(Coin);
        water = 0;

        //清空临时加成会触发 OnCoinChanged，子类可能在这里把植物弄死（如狗尾草），所以后面统一用 ?.
        tempCoinBonus = 0;
        UI?.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }

    /// <summary>
    /// 成熟发钱（<b>所有植物发钱都应该走这里</b>）<br/>
    /// 作用除了加钱，还会按植物类型记进对局报告，供「植物收益排行」使用<br/>
    /// （相同类型的多株植物会合并统计）
    /// </summary>
    protected void GainCoin(int amount)
    {
        if (amount <= 0) return;

        if (MainPlaying.Instance != null) MainPlaying.Instance.coin += amount;

        GameStats.AddPlantCoin(type, amount);
    }

    /// <summary>
    /// 植物被生成时调用，用于绑定事件。植物现在不再允许在构造函数里添加任何事件绑定！
    /// </summary>
    public virtual void Summon()
    {

    }

    /// <summary>
    /// 假死：发布一次「植物死亡」事件，让所有订阅者按"有植物死了"来处理，<b>但植物本身不会消失</b><br/>
    /// 真正死亡请用 MainPlaying.RemovePlant。已经死亡的植物会直接忽略
    /// </summary>
    public void FakeDeath()
    {
        if (UI == null) return;

        PlantDeathEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }

    /// <summary>植物被铲除/销毁时调用，用于解绑事件、清理资源</summary>
    public virtual void Destroy()
    {
        //如果全局Tooltip正在显示这株植物，先隐藏掉
        MainPlaying.Instance?.Tooltip?.HideIfOwner(this);
        UI = null;
        PlantDeathEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }

    /// <summary>
    /// 尝试免除这一次「死亡」（被铲除 / 被杀 / 被顶替）<br/>
    /// 返回 true 表示**取消这次移除**，植物仍留在场上；调用方必须立刻停止后续的销毁流程<br/>
    /// <br/>
    /// ⚠️ 必须在 <see cref="Destroy"/> **之前**判：Destroy 会把 UI 置空并发布死亡事件，
    /// 之后再拦就只剩一个 UI 已空却还在网格里的僵尸对象（点它必崩）。<br/>
    /// 默认不免死；塑料植物重写它。
    /// </summary>
    public virtual bool TryPreventDeath() => false;

    /// <summary>
    /// 询问本植物是否愿意**替** <paramref name="dying"/> 承受这次死亡（叶子伞）<br/>
    /// 返回 true 表示愿意：调用方随后会移除本植物，并且**取消对 dying 的销毁**<br/>
    /// <br/>
    /// 调用方（<see cref="MainPlaying.RemovePlant"/> / <see cref="MainPlaying.ChangePlant"/>）
    /// 只在 dying 的**周围 8 格**里问，所以这里不需要自己判距离。<br/>
    /// 「替死」引起的死亡**不会再被别的叶子伞挡下**（否则两株叶子伞会互相救、无限循环）——这一点由调用方保证。<br/>
    /// 默认不替；叶子伞重写它。
    /// </summary>
    public virtual bool CanSubstituteDeath(Plant dying) => false;

    /// <summary>
    /// 获取本植物上下左右4邻域，越界直接跳过；返回列表元素可为null代表空地
    /// </summary>
    public List<Plant> Get4Neighbors()
    {
        List<Plant> result = new();
        var mp = MainPlaying.Instance;
        int size = mp.size;

        //上下左右
        int[][] dir4 = new int[][]
        {
            new int[]{0, -1},
            new int[]{0, 1},
            new int[]{-1, 0},
            new int[]{1, 0}
        };

        foreach (var dir in dir4)
        {
            int nx = x + dir[0];
            int ny = y + dir[1];
            if (nx >= 0 && nx < size && ny >= 0 && ny < size)
            {
                if (mp.plants[ny][nx] != null)
                    result.Add(mp.plants[ny][nx]);
            }
        }
        return result;
    }

    /// <summary>
    /// 获取本植物8方向邻域（上下左右+四斜角），越界直接跳过；返回列表元素可为null代表空地
    /// </summary>
    public List<Plant> Get8Neighbors()
    {
        List<Plant> result = new();
        var mp = MainPlaying.Instance;
        int size = mp.size;

        int[][] dir8 = new int[][]
        {
            new int[]{0, -1},
            new int[]{0, 1},
            new int[]{-1, 0},
            new int[]{1, 0},
            new int[]{-1, -1},
            new int[]{1, -1},
            new int[]{-1, 1},
            new int[]{1, 1}
        };

        foreach (var dir in dir8)
        {
            int nx = x + dir[0];
            int ny = y + dir[1];
            if (nx >= 0 && nx < size && ny >= 0 && ny < size)
            {
                if (mp.plants[ny][nx] != null)
                    result.Add(mp.plants[ny][nx]);
            }
        }
        return result;
    }
}
