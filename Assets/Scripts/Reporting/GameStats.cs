using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 一局游戏的<b>运行期统计收集器</b>（静态工具，不挂场景、不依赖 MonoBehaviour）<br/>
/// <br/>
/// <b>设计原则</b>：<br/>
/// 1. 这里只负责「收集 + 聚合」，不做任何排版；排版交给
///    <see cref="GameReportWriter"/>，两边互不干扰。<br/>
/// 2. 对外只有窄接口（<c>AddXxx</c> / <c>LogXxx</c>），业务代码里每个埋点都只有一行，
///    以后要加新指标只需在这里加方法，不用回头改一堆文件。<br/>
/// 3. 所有聚合都<b>按类型</b>（PlantType / RelicType）累加，
///    所以场上先后出现两株金银花会合并统计。<br/>
/// <br/>
/// <b>生命周期</b>：<see cref="MainPlaying.Init"/> 里调 <see cref="Reset"/> 开新一局；
/// 对局结束时由 <see cref="BuildReport"/> 汇总成 <see cref="RunReport"/>。
/// </summary>
public static class GameStats
{
    // ==================================================================
    // 聚合容器
    // ==================================================================

    /// <summary>植物：累计为玩家赚到的金币</summary>
    private static readonly Dictionary<PlantType, int> plantCoin = new();

    /// <summary>遗物：累计为玩家赚到的金币（<b>不含回收返还</b>）</summary>
    private static readonly Dictionary<RelicType, int> relicCoin = new();

    /// <summary>
    /// 遗物：累计<b>辅助</b>多赚到的金币（靠加成让植物多产出的那部分）<br/>
    /// <b>单开一个桶</b>：这笔钱在上面的 <see cref="plantCoin"/> 里已经全算给植物了，
    /// 混进 <see cref="relicCoin"/> 会让报告重复统计。玩家看到的应该是
    /// 「植物赚了 X」+「遗物还额外帮忙多赚了 Y（Y 含在 X 里）」。
    /// </summary>
    private static readonly Dictionary<RelicType, int> relicAssistCoin = new();

    /// <summary>遗物：累计为玩家赚到的水</summary>
    private static readonly Dictionary<RelicType, int> relicWater = new();

    /// <summary>植物作为「源头」使其他植物额外生长的次数</summary>
    private static readonly Dictionary<PlantType, int> plantGrowthGiven = new();

    /// <summary>植物作为「源头」使其他植物额外成熟的次数</summary>
    private static readonly Dictionary<PlantType, int> plantMatureGiven = new();

    /// <summary>遗物作为「源头」使其他植物额外生长的次数</summary>
    private static readonly Dictionary<RelicType, int> relicGrowthGiven = new();

    /// <summary>遗物作为「源头」使其他植物额外成熟的次数</summary>
    private static readonly Dictionary<RelicType, int> relicMatureGiven = new();

    private static SpendSummary spend = new();
    private static readonly List<RentRecord> rents = new();
    private static readonly List<EventRecord> events = new();

    // ==================================================================
    // 名称缓存（名字是静态的，不用跟着 Reset 清）
    // ==================================================================

    private static readonly Dictionary<PlantType, string> plantNameCache = new();
    private static readonly Dictionary<RelicType, string> relicNameCache = new();

    /// <summary>植物中文名（从工厂实例上取，带缓存）</summary>
    public static string PlantName(PlantType type)
    {
        if (plantNameCache.TryGetValue(type, out string cached)) return cached;

        string name = type.ToString();

        try
        {
            Plant p = PlantFactory.Instance.GetPlant(type);
            if (p != null && !string.IsNullOrEmpty(p.name)) name = p.name;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[报告] 取植物名失败 {type}：{ex.Message}");
        }

        plantNameCache[type] = name;
        return name;
    }

    /// <summary>遗物中文名（从工厂实例上取，带缓存）</summary>
    public static string RelicName(RelicType type)
    {
        if (relicNameCache.TryGetValue(type, out string cached)) return cached;

        string name = type.ToString();

        try
        {
            Relic r = RelicFactory.Instance.GetRelic(type);
            if (r != null && !string.IsNullOrEmpty(r.name)) name = r.name;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[报告] 取遗物名失败 {type}：{ex.Message}");
        }

        relicNameCache[type] = name;
        return name;
    }

    // ==================================================================
    // 生命周期
    // ==================================================================

    /// <summary>
    /// 开新一局：清空所有统计（<b>名称缓存不清</b>）
    /// </summary>
    public static void Reset()
    {
        plantCoin.Clear();
        relicCoin.Clear();
        relicAssistCoin.Clear();
        relicWater.Clear();

        plantGrowthGiven.Clear();
        plantMatureGiven.Clear();
        relicGrowthGiven.Clear();
        relicMatureGiven.Clear();

        spend = new SpendSummary();
        rents.Clear();
        events.Clear();
    }

    /// <summary>当前是第几天（灾难/植物事件埋点用）</summary>
    private static int CurrentDay => MainPlaying.Instance != null ? MainPlaying.Instance.dayCount : 0;

    // ==================================================================
    // 收益埋点
    // ==================================================================

    /// <summary>某类植物为玩家赚了钱</summary>
    public static void AddPlantCoin(PlantType type, int amount)
    {
        if (amount <= 0) return;

        plantCoin.TryGetValue(type, out int old);
        plantCoin[type] = old + amount;
    }

    /// <summary>某类遗物为玩家赚了钱（回收返还<b>不算</b>，走 <see cref="AddRelicRefund"/>）</summary>
    public static void AddRelicCoin(RelicType type, int amount)
    {
        if (amount <= 0) return;

        relicCoin.TryGetValue(type, out int old);
        relicCoin[type] = old + amount;
    }

    /// <summary>
    /// 某类遗物<b>辅助</b>多赚了多少钱（通过金币加成让植物多产出的部分）<br/>
    /// 与 <see cref="AddRelicCoin"/> 分开记账：这笔钱在植物收益里已经算过了
    /// </summary>
    public static void AddRelicAssistCoin(RelicType type, int amount)
    {
        if (amount <= 0) return;

        relicAssistCoin.TryGetValue(type, out int old);
        relicAssistCoin[type] = old + amount;
    }

    /// <summary>某类遗物为玩家赚了水</summary>
    public static void AddRelicWater(RelicType type, int amount)
    {
        if (amount <= 0) return;

        relicWater.TryGetValue(type, out int old);
        relicWater[type] = old + amount;
    }

    // ==================================================================
    // 生长 / 成熟 归属埋点
    // ==================================================================

    /// <summary>
    /// 记录「<paramref name="source"/> 让 <paramref name="target"/> 额外生长了 1 次」<br/>
    /// 只由 <see cref="Plant.WaterOnce"/> 在 <c>water.isPlayerWater == false</c> 且有 source 时调用
    /// </summary>
    public static void AddGrowth(object source, Plant target)
    {
        if (source == null || target == null) return;

        if (source is Plant fromPlant)
        {
            plantGrowthGiven.TryGetValue(fromPlant.type, out int old);
            plantGrowthGiven[fromPlant.type] = old + 1;
        }
        else if (source is Relic fromRelic)
        {
            relicGrowthGiven.TryGetValue(fromRelic.type, out int old);
            relicGrowthGiven[fromRelic.type] = old + 1;
        }
    }

    /// <summary>
    /// 记录「<paramref name="source"/> 让 <paramref name="target"/> <b>直接</b>成熟了 1 次」<br/>
    /// 只统计「不是靠生长凑满的成熟」，所以 <see cref="Plant.WaterOnce"/> 里凑满的那次<b>不记</b>
    /// </summary>
    public static void AddMaturity(object source, Plant target)
    {
        if (source == null || target == null) return;

        if (source is Plant fromPlant)
        {
            plantMatureGiven.TryGetValue(fromPlant.type, out int old);
            plantMatureGiven[fromPlant.type] = old + 1;
        }
        else if (source is Relic fromRelic)
        {
            relicMatureGiven.TryGetValue(fromRelic.type, out int old);
            relicMatureGiven[fromRelic.type] = old + 1;
        }
    }

    /// <summary>
    /// 执行一次「让某植物<b>直接</b>成熟」的调用，并自动判断是否真的成熟了再记账<br/>
    /// <br/>
    /// 用 <see cref="Plant.MatureCount"/> 前后对比来判断：被每日成熟上限拦下时它不会自增，
    /// 也就不会误记。这样调用点只需包一层，不用改 <see cref="Plant.Maturing"/> 的签名
    /// （那方法有二十多个子类重写）。
    /// </summary>
    /// <param name="source">造成这次成熟的植物 / 遗物</param>
    /// <param name="target">被催熟的植物</param>
    /// <param name="matureAction">真正执行成熟的调用，通常是 <c>() =&gt; target.Maturing()</c></param>
    public static void TrackForcedMaturity(object source, Plant target, Action matureAction)
    {
        if (matureAction == null) return;

        if (source == null || target == null)
        {
            matureAction();
            return;
        }

        int before = target.MatureCount;
        matureAction();

        if (target.MatureCount > before) AddMaturity(source, target);
    }

    // ==================================================================
    // 消费埋点
    // ==================================================================

    /// <summary>买了一株植物，花了多少钱</summary>
    public static void AddPlantSpend(int amount)
    {
        if (amount < 0) return;

        spend.plantCount++;
        spend.plantCoin += amount;
    }

    /// <summary>
    /// 撤销一笔植物消费：玩家「买了但没放下」又按 ESC 取消时调用<br/>
    /// 不撤销的话报告里会把没买成的植物也算进支出
    /// </summary>
    public static void CancelPlantSpend(int amount)
    {

        if (spend.plantCount > 0) spend.plantCount--;

        spend.plantCoin -= amount;
        if (spend.plantCoin < 0) spend.plantCoin = 0;
    }

    /// <summary>刷新了一次商店，花了多少钱（免费刷新传 0，只计次数）</summary>
    public static void AddRefreshSpend(int amount)
    {
        if (amount < 0) return;

        spend.refreshCount++;
        spend.refreshCoin += amount;
    }

    /// <summary>买了一次除草剂，花了多少钱</summary>
    public static void AddHerbicideSpend(int amount)
    {
        if (amount < 0) return;

        spend.herbicideCount++;
        spend.herbicideCoin += amount;
    }

    /// <summary>买了一个遗物，花了多少钱</summary>
    public static void AddRelicSpend(int amount)
    {
        if (amount < 0) return;

        spend.relicCount++;
        spend.relicCoin += amount;
    }

    /// <summary>回收了一个遗物，返还了多少钱（<b>明确不计入遗物收益</b>）</summary>
    public static void AddRelicRefund(int amount)
    {
        if (amount <= 0) return;

        spend.relicRefundCoin += amount;
    }

    /// <summary>买了一个商店一次性升级（额外遗物商品 / 额外遗物栏位）</summary>
    public static void AddUpgradeSpend(int amount)
    {
        if (amount < 0) return;

        spend.upgradeCount++;
        spend.upgradeCoin += amount;
    }

    // ==================================================================
    // 事件流水埋点
    // ==================================================================

    /// <summary>
    /// 「第x天，第x排x列xx植物生成了」<br/>
    /// 坐标内部是 0 起（<c>plants[y][x]</c>），报告里显示 1 起
    /// </summary>
    public static void LogPlantPlanted(Plant plant, int x, int y)
    {
        if (plant == null) return;

        int day = CurrentDay;
        int row = y + 1;
        int column = x + 1;
        string name = PlantName(plant.type);

        events.Add(new EventRecord
        {
            day = day,
            kind = ReportKinds.EventPlanted,
            id = plant.type.ToString(),
            name = name,
            row = row,
            column = column,
            text = $"第{day}天，第{row}排第{column}列 {name} 生成了",
        });
    }

    /// <summary>「第x天，第x排x列xx植物死亡了」（所有死亡都记：灾难/被顶替/互杀/除草剂/自己枯死）</summary>
    public static void LogPlantDeath(Plant plant, int x, int y)
    {
        if (plant == null) return;

        int day = CurrentDay;
        int row = y + 1;
        int column = x + 1;
        string name = PlantName(plant.type);

        events.Add(new EventRecord
        {
            day = day,
            kind = ReportKinds.EventDeath,
            id = plant.type.ToString(),
            name = name,
            row = row,
            column = column,
            text = $"第{day}天，第{row}排第{column}列 {name} 死亡了",
        });
    }

    /// <summary>「第x天，xx遗物被购买」</summary>
    public static void LogRelicBought(Relic relic)
    {
        if (relic == null) return;

        int day = CurrentDay;
        string name = RelicName(relic.type);

        events.Add(new EventRecord
        {
            day = day,
            kind = ReportKinds.EventRelicBought,
            id = relic.type.ToString(),
            name = name,
            text = $"第{day}天，{name}遗物 被购买了",
        });
    }

    /// <summary>「第x天，xx遗物被回收」</summary>
    public static void LogRelicSold(Relic relic)
    {
        if (relic == null) return;

        int day = CurrentDay;
        string name = RelicName(relic.type);

        events.Add(new EventRecord
        {
            day = day,
            kind = ReportKinds.EventRelicSold,
            id = relic.type.ToString(),
            name = name,
            text = $"第{day}天，{name}遗物 被回收了",
        });
    }

    /// <summary>「第x天，xx灾难发生了」（不记结束）</summary>
    public static void LogDisaster(string disasterName)
    {
        if (string.IsNullOrEmpty(disasterName)) return;

        int day = CurrentDay;

        events.Add(new EventRecord
        {
            day = day,
            kind = ReportKinds.EventDisaster,
            id = disasterName,
            name = disasterName,
            text = $"第{day}天，{disasterName}灾难 发生了",
        });
    }

    // ==================================================================
    // 交租埋点
    // ==================================================================

    /// <summary>
    /// 记录一次交租（前 / 金额 / 后 都记下来）<br/>
    /// 交不起租导致游戏结束时也调这个（<paramref name="paid"/> 传 false），
    /// 这样报告里能看到「当时有多少钱、要交多少、差在哪」
    /// </summary>
    public static void LogRent(int day, int coinBefore, int rent, int coinAfter, bool paid = true)
    {

        rents.Add(new RentRecord(day, coinBefore, rent, coinAfter, paid));

        //只有真的交上了才算进「总租金支出」
        if (paid) spend.rentCoin += rent;
    }

    // ==================================================================
    // 汇总
    // ==================================================================

    /// <summary>
    /// 把这一局收集到的数据汇总成一份报告<br/>
    /// 只做「算排名 + 拼数据」，不碰文件、不排版
    /// </summary>
    /// <param name="victory">true = 通关，false = 失败</param>
    /// <param name="endDay">失败的那一天 / 通关的那一天</param>
    /// <param name="coinAtEnd">结束时持有的金币</param>
    /// <param name="shortfall">失败时还差多少钱（胜利传 0）</param>
    /// <param name="surplus">胜利时多出来的钱（失败传 0）</param>
    /// <param name="endless">是否进入了无尽模式</param>
    public static RunReport BuildReport(bool victory, int endDay, int coinAtEnd, int shortfall = 0, int surplus = 0, bool endless = false)
    {
        Difficulty difficulty = GameSettings.Current;

        RunReport report = new()
        {
            generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            difficultyName = GameSettings.DifficultyLabel(difficulty),
            difficultyId = difficulty.ToString(),
            victory = victory,
            endless = endless,
            endDay = endDay,
            coinAtEnd = coinAtEnd,
            shortfall = shortfall,
            surplus = surplus,
        };

        //---- 消费 / 交租 / 事件 ----
        report.spend = spend;
        report.rents.AddRange(rents);
        report.events.AddRange(events);

        //---- 排行 ----
        report.plantCoinTop = RankPlant(plantCoin, ReportKinds.RankCoin, 10);
        report.relicCoinTop = RankRelic(relicCoin, ReportKinds.RankCoin, 5);
        report.relicAssistCoinTop = RankRelic(relicAssistCoin, ReportKinds.RankAssistCoin, 5);
        report.relicWaterRank = RankRelic(relicWater, ReportKinds.RankWater, int.MaxValue);

        //辅助收益合计（报告里用来解释「不与植物收益重复」）
        report.assistCoinTotal = 0;
        for (int i = 0; i < report.relicAssistCoinTop.Count; i++) report.assistCoinTotal += report.relicAssistCoinTop[i].amount;

        report.plantGrowthTop = RankPlant(plantGrowthGiven, ReportKinds.RankGrowth, 5);
        report.plantMatureTop = RankPlant(plantMatureGiven, ReportKinds.RankMature, 5);
        report.relicGrowthTop = RankRelic(relicGrowthGiven, ReportKinds.RankGrowth, 5);
        report.relicMatureTop = RankRelic(relicMatureGiven, ReportKinds.RankMature, 5);

        //---- 最赚钱的那一个（植物 vs 遗物 取大）----
        FillTopEarner(report);

        return report;
    }

    /// <summary>在植物榜和遗物榜的第一名之间取更大的那个，填进 topEarner*</summary>
    private static void FillTopEarner(RunReport report)
    {
        StatRecord bestPlant = report.plantCoinTop.Count > 0 ? report.plantCoinTop[0] : null;
        StatRecord bestRelic = report.relicCoinTop.Count > 0 ? report.relicCoinTop[0] : null;

        //两边都有：取金额大的；一样大时植物优先（更符合玩家直觉）
        if (bestPlant != null && bestRelic != null)
        {
            if (bestRelic.amount > bestPlant.amount)
            {
                report.topEarnerName = bestRelic.name;
                report.topEarnerKind = ReportKinds.StatRelic;
                report.topEarnerAmount = bestRelic.amount;
            }
            else
            {
                report.topEarnerName = bestPlant.name;
                report.topEarnerKind = ReportKinds.StatPlant;
                report.topEarnerAmount = bestPlant.amount;
            }
            return;
        }

        if (bestPlant != null)
        {
            report.topEarnerName = bestPlant.name;
            report.topEarnerKind = ReportKinds.StatPlant;
            report.topEarnerAmount = bestPlant.amount;
            return;
        }

        if (bestRelic != null)
        {
            report.topEarnerName = bestRelic.name;
            report.topEarnerKind = ReportKinds.StatRelic;
            report.topEarnerAmount = bestRelic.amount;
        }
    }

    // ==================================================================
    // 排行工具
    // ==================================================================

    private static List<StatRecord> RankPlant(Dictionary<PlantType, int> source, string rankKind, int maxCount)
    {
        return Rank(source, ReportKinds.StatPlant, rankKind, maxCount, PlantName);
    }

    private static List<StatRecord> RankRelic(Dictionary<RelicType, int> source, string rankKind, int maxCount)
    {
        return Rank(source, ReportKinds.StatRelic, rankKind, maxCount, RelicName);
    }

    /// <summary>
    /// 通用排行：过滤掉 0 值 → 按数值降序（相同则按名字升序，保证每次跑结果一致）→ 截断
    /// </summary>
    private static List<StatRecord> Rank<TEnum>(
        Dictionary<TEnum, int> source,
        string kind,
        string rankKind,
        int maxCount,
        Func<TEnum, string> nameOf)
    {
        List<StatRecord> list = new();

        if (source != null)
        {
            foreach (KeyValuePair<TEnum, int> kv in source)
            {
                if (kv.Value <= 0) continue;

                list.Add(new StatRecord(kind, kv.Key.ToString(), nameOf(kv.Key), kv.Value));
            }
        }

        list.Sort((a, b) =>
        {
            int byAmount = b.amount.CompareTo(a.amount);
            return byAmount != 0 ? byAmount : string.CompareOrdinal(a.name, b.name);
        });

        if (maxCount >= 0 && list.Count > maxCount) list.RemoveRange(maxCount, list.Count - maxCount);

        return list;
    }
}
