using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Plant
{
    public string name;
    /// <summary>
    /// 生长值（带加成层）<br/>
    /// <b>基础值写 <c>growthTime.baseValue</c></b>；Buff 等临时效果往加成层里写，
    /// 读取时一律用 <see cref="Data.Value"/>（或直接参与运算，运算符已重载）
    /// </summary>
    public Data growthTime;
    /// <summary>当前生长值</summary>
    public int water;

    /// <summary>
    /// 成熟时获得的金币数量（最终值，已保底 0）<br/>
    /// <b>基础值写 <c>coin.baseValue</c></b>；Buff、遗物等一切加成都往加成层里写，
    /// 读的时候直接用 <c>coin</c>（隐式转 int）或 <c>coin.Value()</c>
    /// </summary>
    public Data coin;

    // 两个加成槽的「来源」标识：每株植物有自己的 coin 实例，静态常量不会串台
    private static readonly object TempCoinSource = new();

    /// <summary>
    /// 归因遗物辅助收益的回调（每株植物一个，避免每次成熟都分配闭包）
    /// </summary>
    private readonly System.Action<object, int> assistSink;

    /// <summary>
    /// 本次成熟是否真的发过钱（<see cref="GainCoin"/> 被调过）<br/>
    /// 用来在 <see cref="ClearPerMatureBonuses"/> 里决定要不要归因 ——
    /// 吞金蔓这类「成熟但不发钱」的植物不该把遗物的功劳记上
    /// </summary>
    private bool paidCoinThisMature;

    private int GetCoinBonus(object source) => coin.Get(DataLayer.PostMulAdd, source);

    /// <summary>让某个槽等于 <paramref name="value"/>（自动夹到 ≥0，差值写进 coin 的加成层）</summary>
    private void SetCoinBonus(object source, int value)
    {
        int delta = Mathf.Max(value, 0) - GetCoinBonus(source);
        if (delta != 0) coin.Add(DataLayer.PostMulAdd, source, delta);
    }

    /// <summary>临时金币加成（成熟后清零），最低 0</summary>
    public int tempCoinBonus
    {
        get { return GetCoinBonus(TempCoinSource); }
        set { SetCoinBonus(TempCoinSource, value); }
    }

    /// <summary>
    /// 金币相关的值发生变化后调用（由 <see cref="Data.OnChanged"/> 挂上来）<br/>
    /// 供子类对「获取金币数变了」做出反应（例如狗尾草：获取金币数降到 0 就枯死）<br/>
    /// **注意**：重写实现必须能容忍 UI 为 null、自身字段尚未初始化的情况
    /// </summary>
    protected virtual void OnCoinChanged() { }

    // ==================================================================
    // Buff 标记（格子上的 ● ）
    // ==================================================================

    /// <summary>金币被 Buff 改过时的标记</summary>
    public string CoinBuffTag => BuildBuffTag(coin.Value(), coin.baseValue, growthValueIsGood: false);

    /// <summary>成长值被 Buff 改过时的标记</summary>
    public string GrowthBuffTag => BuildBuffTag(growthTime.Value(), growthTime.baseValue, growthValueIsGood: true);

    /// <summary>
    /// 生成格子数值后面的圆点标记：<b>没有 Buff 改动该属性时返回空串</b><br/>
    /// <paramref name="growthValueIsGood"/>：成长值方向相反（越低越容易成熟），所以 -N 是绿、+N 是红
    /// </summary>
    private static string BuildBuffTag(int current, int baseValue, bool growthValueIsGood)
    {
        if (current == baseValue) return "";

        bool good = growthValueIsGood ? current < baseValue : current > baseValue;
        string hex = good ? BuffManager.GoodColorHex : BuffManager.BadColorHex;

        return $"<color={hex}>●</color>";
    }

    /// <summary>
    /// 本植物的 Buff 管理器（每株各一个）<br/>
    /// <b>Buff 只写增量层，不碰基础值</b>，最终数值由 getter 现算，所以撤销永远精确
    /// </summary>
    public BuffManager buffs { get; private set; }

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
        SpecialName.Orchid,
    };

    /// <summary>
    /// 流派标签文本：单个是「花类」，多个用分号连接「草类;花类」，<br/>
    /// 所有流派全带（融合植物 / 我全都要）时统一简写成「所有类」；<br/>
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

            //所有流派全有就简化，否则拼出来太长
            if (parts.Count == TribeDisplayOrder.Length) return "所有类";

            return string.Join(";", parts);
        }
    }

    /// <summary>
    /// 带流派标签的显示名，如「(花类)昙花」「(草类;花类)死亡草」「(所有类)融合植物」<br/>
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
            case SpecialName.Orchid: return "兰类";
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

    virtual public string Description => $"成熟时获得{coin}金币。";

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
        //⚠ 必须最先建：下面给 coin 赋值会触发 OnCoinChanged，子类重写里可能读 coin → 读 buffs
        buffs = new BuffManager(this);

        //归因回调（不捕获任何东西，只是把方法做成委托，避免每次成熟都分配闭包）
        assistSink = HandleCoinContribution;

        this.name = name;
        this.type = type;

        //金币变化要通知子类（狗尾草之类靠它做连锁反应）；保底 0，所以 "{"成熟不会出现负收益
        this.coin = new Data(coin) { minValue = 0, OnChanged = OnCoinChanged };

        //成长值保底 1：减益 Buff 不能把它压到 0，否则会一直「水够 → 立即成熟」
        this.growthTime = new Data(growthTime) { minValue = 1 };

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

        growthTime.baseValue -= applied;

        //减少成长值后，当前水量可能已经够了 → 成熟一次
        CheckMatureAfterGrowthTimeReduced();

        return applied;
    }

    /// <summary>
    /// 成长值可能变化之后调用：若当前水量已达到（或超过）新的成长值，立即成熟一次<br/>
    /// 成熟会把 water 清零，所以最多只成熟一次<br/>
    /// <br/>
    /// <b>两个调用方：</b><br/>
    /// · <see cref="ReduceGrowthTime"/>（直接扣基础成长值）；<br/>
    /// · <see cref="BuffManager"/> 增删 Buff 后（光环减成长值时，早先浇的水可能已经够了）。<br/>
    /// 成长值<b>变大</b>时这里必然不成立（水只会更不够），直接 return，所以可以无脑调。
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

        //coin 最终值保底 0，这里取 Min 是为了得到“实际扣减量”给调用方记账
        int applied = Mathf.Min(amount, coin.Value());
        if (applied <= 0) return 0;

        coin.baseValue -= applied;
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
    /// <param name="waterFrom">
    /// 这次生长的<b>水来源</b>（玩家 / 蘑菇 / 滋养，可多个同时成立）。<br/>
    /// 什么都不传 = 纯系统来源（灾难逼迫成长等）。<b>只有非玩家浇水才会计入报告的「生长排行」</b>
    /// </param>
    /// <param name="source">
    /// 造成这次生长的植物 / 遗物（报告归属用）。玩家浇水、灾难逼迫生长等都传 null
    /// </param>
    virtual public bool WaterOnce(WaterSource waterFrom = default, object source = null)
    {
        //已经从场上移除了（销毁时 UI 会被置空）：浇水队列里可能还留着它，直接忽略
        if (UI == null) return false;

        if (!HasMatureQuota)
        {
            UI.UpdateInfos();
            return false;
        }

        //生长前事件：订阅者可以把 CanWater 置 false，否决这次生长
        PlantWateredEventArgs e = new() { plant = this, water = waterFrom };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        //被否决，或订阅者顺手把植物弄死了（Destroy 会把 UI 置空）
        if (!e.CanWater || UI == null) return false;

        water++;
        UI.SummonWaterNumber(1);

        //图鉴报告：非玩家浇水 + 有明确源头，才计入「生长排行」
        if (!waterFrom.isPlayerWater && source != null) GameStats.AddGrowth(source, this);

        //生长成功事件（在判定成熟前发布，成熟的那一次也算一次生长）
        PlantGrewEventArgs grewEvent = new() { plant = this, water = waterFrom };
        MainPlaying.Instance.eventAggregator.Publish(ref grewEvent);

        //订阅者可能把植物弄死了（Destroy 会把 UI 置空），先确认还活着
        if (UI == null) return true;

        //娇贵一类：成长后回调（可能掉层，进而改数值 → 可能当场成熟）
        //把水来源传下去：「滋养」浇水不会让娇贵掉层
        buffs?.NotifyOwnerGrew(waterFrom);

        //回调里同样可能把植物弄死 / 弄成熟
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

    /// <summary>
    /// 成熟收尾：清掉所有「只对本次成熟有效」的加成<br/>
    /// = <see cref="tempCoinBonus"/> 槽清空 + 移除 <see cref="Buff.ClearOnMature"/> 为 true 的 Buff<br/>
    /// <br/>
    /// <b>⚠ 所有重写了 <see cref="Maturing"/> 且不调 base 的植物，都必须调这个方法</b>，
    /// 否则 <c>tempCoinBonus</c> 会被清、而 Buff 层数会一直挂着（试水时踩到过）<br/>
    /// <br/>
    /// 另外这里也是<b>遗物辅助收益的唯一归因点</b>：本方法是「一次成熟」必经且只过一次的位置，
    /// 放在这里可以避免星星果那种「一次成熟发两笔钱」被重复统计。
    /// </summary>
    protected void ClearPerMatureBonuses()
    {
        //⚠ 必须在清加成之前归因：这时 coin 里还是本次实际发钱用的那套加成
        if (paidCoinThisMature)
        {
            paidCoinThisMature = false;
            AttributeRelicAssistedCoin();
        }

        coin.Remove(DataLayer.PostMulAdd, TempCoinSource);
        buffs?.RemovePerMature();
    }

    virtual public void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;
        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;

        //清空临时加成会触发 OnCoinChanged，子类可能在这里把植物弄死（如狗尾草），所以后面统一用 ?.
        ClearPerMatureBonuses();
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
        //标记「这次成熟确实发过钱」：归因放在 ClearPerMatureBonuses 里做，
        //那里是**每次成熟只走一次**的锚点（星星果这类一次成熟会发两笔钱，放在这里会重复计）
        paidCoinThisMature = true;

        if (amount <= 0) return;

        if (MainPlaying.Instance != null) MainPlaying.Instance.coin += amount;

        GameStats.AddPlantCoin(type, amount);
    }

    /// <summary>
    /// 把本次收成里<b>由遗物加成造成的那部分金币</b>记到对应遗物头上<br/>
    /// <br/>
    /// <b>为什么能算出来</b>：<see cref="Data"/> 的加成层本来就是「来源 → 数值」记账，
    /// 而加成 <see cref="Buff"/> 又带 <see cref="Buff.source"/>（施加者）。
    /// 所以只要遍历 <see cref="coin"/> 的加成层，就能知道「这几点是哪个遗物加的」。<br/>
    /// <br/>
    /// <b>规则（用户 2026-11-05 定的）：</b><br/>
    /// · 只记<b>正贡献</b>（诅咒扣钱不算遗物的负收益）；<br/>
    /// · 被诅咒压到 0 也照记 —— 遗物确实让每笔收成多了这几点；<br/>
    /// · <b>只记不扣</b>：植物自己的收益照常全额算给植物，不从它身上分走一部分。
    /// </summary>
    private void AttributeRelicAssistedCoin()
    {
        coin.ForEachContribution(DataLayer.PostMulAdd, assistSink);
    }

    /// <summary>
    /// <see cref="AttributeRelicAssistedCoin"/> 的回调（做成字段复用，避免每次成熟都分配闭包）
    /// </summary>
    private void HandleCoinContribution(object source, int delta)
    {
        if (delta <= 0) return;

        //加成层的键是 Buff 实例，Buff.source 才是施加它的遗物
        if (!(source is Buff buff)) return;
        if (!(buff.source is Relic relic)) return;

        relic.RecordAssistedCoin(delta);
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
        //如果全局Tooltip / Buff 面板正在显示这株植物，先隐藏掉（两个一起关，否则面板会残留）
        MainPlaying.Instance?.HidePlantDescription(this);

        //⚠ 必须在 UI 置空之前清 Buff：OnRemove 里可能要刷 UI
        buffs?.Clear();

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
