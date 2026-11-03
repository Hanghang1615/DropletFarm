using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 「影响其他植物属性」的光环工具类（臭臭花、黄金果、龙宫果等同类植物的通用实现）<br/>
/// <br/>
/// 生效范围由 `collector` 决定：<br/>
/// - 不传（默认）→ 上下左右 **4 格**（臭臭花、黄金果）<br/>
/// - 传 <see cref="CollectAllPlants"/> → **全场所有植物**（龙宫果）<br/>
/// <br/>
/// 参数含义（**带符号的增量**）：<br/>
/// - `growthDelta = -1` → 成长值 -1（保底 1）<br/>
/// - `growthDelta = +2` → 成长值 +2<br/>
/// - `coinDelta = -1`   → 金币值 -1（保底 0）<br/>
/// - `coinDelta = +3`   → 金币值 +3<br/>
/// - `filter`           → 只影响满足条件的植物（如「只影响果类」）；传 null 表示影响所有植物<br/>
/// - `includeOwner`     → 宿主自己是否也受影响（龙宫果要对「场上所有果类」生效，包含自己）<br/>
/// <br/>
/// 已经考虑到的坑：<br/>
/// - 风滚草会自己跑掉 / 季风会交换位置 → 订阅 PlantMovedEventArgs 重算；<br/>
/// - 被影响的植物可能在自己离开之前就死了 → 订阅 PlantDeathEventArgs，死掉的只丢弃记录不还原；<br/>
/// - 格子被原地替换（ChangePlant）→ 订阅 PlantPlantedEventArgs；<br/>
/// - 成长值被扣到 1 以下是没有意义的 → 统一走 Plant.ReduceGrowthTime（保底1），并记录**实际施加的增量**，<br/>
///   这样「本来只有1、扣了0」的植物在还原时不会被凭空加回去；<br/>
/// - 数值变化可能让植物立刻成熟甚至死亡 → 用 refreshing/dirty 做重入保护，迭代到稳定而不是递归。<br/>
/// <br/>
/// 用法：<br/>
/// <code>
/// // 臭臭花：上下左右各 -1
/// public override void Summon() { aura = new StatAura(this, -1, -1); aura.Subscribe(); }
///
/// // 黄金果：上下左右的果类金币值 +3
/// public override void Summon() { aura = new StatAura(this, 0, +3, IsFruit); aura.Subscribe(); }
///
/// // 龙宫果：全场所有果类（含自己）成长值 -1
/// public override void Summon() { aura = new StatAura(this, -1, 0, IsFruit, StatAura.CollectAllPlants, true); aura.Subscribe(); }
///
/// public override void Destroy() { aura?.Dispose(); aura = null; base.Destroy(); }
/// </code>
/// </summary>
public class StatAura
{
    /// <summary>目标收集方式：把候选植物塞进 output</summary>
    public delegate void TargetCollector(Plant owner, HashSet<Plant> output);

    private readonly Plant owner;

    /// <summary>每次进范围要施加的成长值增量（负=减少，正=增加）</summary>
    private readonly int growthDelta;

    /// <summary>每次进范围要施加的金币值增量（负=减少，正=增加）</summary>
    private readonly int coinDelta;

    /// <summary>只有满足条件的植物才会被影响；null 表示影响全部</summary>
    private readonly Predicate<Plant> filter;

    /// <summary>收集受影响候选植物的方式；null = 上下左右4格</summary>
    private readonly TargetCollector collector;

    /// <summary>宿主自己是否也受影响</summary>
    private readonly bool includeOwner;

    /// <summary>
    /// 被本光环影响过的植物 → **实际施加的带符号增量**（用于精确还原）
    /// </summary>
    private readonly Dictionary<Plant, (int growth, int coin)> applied = new();

    /// <summary>
    /// 是否正在重算（改成长值可能连锁触发成熟/死亡，进而再次触发本类的 Refresh）
    /// </summary>
    private bool refreshing;

    /// <summary>
    /// 重算期间又发生了变化：本轮结束后需要再算一次
    /// </summary>
    private bool dirty;

    public StatAura(Plant owner, int growthDelta, int coinDelta,
                    Predicate<Plant> filter = null,
                    TargetCollector collector = null,
                    bool includeOwner = false)
    {
        this.owner = owner;
        this.growthDelta = growthDelta;
        this.coinDelta = coinDelta;
        this.filter = filter;
        this.collector = collector;
        this.includeOwner = includeOwner;
    }

    /// <summary>
    /// 现成的「全场所有植物」收集器（龙宫果用）
    /// </summary>
    public static void CollectAllPlants(Plant owner, HashSet<Plant> output)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null) output.Add(p);
            }
        }
    }

    /// <summary>
    /// 开始生效：订阅场地变化事件，并立即结算一次
    /// </summary>
    public void Subscribe()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        mp.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        mp.eventAggregator.Subscribe<PlantMovedEventArgs>(OnMoved);

        Refresh();
    }

    /// <summary>
    /// 停止生效并还原所有影响（宿主被移除时调用）
    /// </summary>
    public void Dispose()
    {
        var mp = MainPlaying.Instance;
        if (mp != null)
        {
            mp.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);
            mp.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
            mp.eventAggregator.Unsubscribe<PlantMovedEventArgs>(OnMoved);
        }

        RestoreAll();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物：直接丢弃记录（不还原，它已经不在场上了）
        if (e.plant != null) applied.Remove(e.plant);

        //死亡会改变受影响构成，重算一次
        Refresh();
    }

    /// <summary>
    /// 重算：离开范围的还原、进入范围的施加。可反复调用，结果始终与当前场地一致。<br/>
    /// 注意：改成长值可能让植物立刻成熟（甚至死亡），死亡会回调本类的 OnPlantDeath 再次请求重算，
    /// 所以这里用 refreshing/dirty 做重入保护，改成「迭代到稳定」而不是递归。
    /// </summary>
    public void Refresh()
    {
        if (refreshing)
        {
            //已经在一轮重算里了：标记一下，等本轮结束后再补算
            dirty = true;
            return;
        }

        refreshing = true;
        try
        {
            const int maxPass = 8;   //防御性上限，避免极端连锁导致死循环
            int pass = 0;

            do
            {
                dirty = false;

                if (!RefreshOnce()) break;   //宿主已死：不再继续

            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }
    }

    /// <summary>
    /// 执行一轮重算。返回 false 表示宿主已不在场上、光环已经全量还原。
    /// </summary>
    private bool RefreshOnce()
    {
        //宿主自己已经死了（Destroy 会把 UI 置空）：不该再影响任何人
        if (owner == null || owner.UI == null)
        {
            RestoreAll();
            return false;
        }

        //1) 收集候选植物
        HashSet<Plant> candidates = new();
        if (collector != null)
        {
            collector(owner, candidates);
        }
        else
        {
            foreach (Plant p in owner.Get4Neighbors()) candidates.Add(p);
        }

        //2) 过滤出当前应当受影响的植物
        HashSet<Plant> current = new();
        foreach (Plant p in candidates)
        {
            if (p == null || p.UI == null) continue;
            if (p == owner && !includeOwner) continue;
            if (filter != null && !filter(p)) continue;

            current.Add(p);
        }

        //3) 先还原「不在范围内 / 已经死了」的
        List<Plant> toRemove = new();
        foreach (var kv in applied)
        {
            Plant p = kv.Key;

            if (p == null || p.UI == null || !current.Contains(p))
            {
                RestoreOne(p, kv.Value);
                toRemove.Add(p);
            }
        }
        foreach (Plant p in toRemove) applied.Remove(p);

        //4) 再给「新进入范围」的施加效果
        foreach (Plant p in current)
        {
            if (applied.ContainsKey(p)) continue;

            //改成长值可能会让这株植物立刻成熟（甚至死亡）
            int appliedGrowth = ApplyGrowth(p);

            int appliedCoin = 0;
            if (p.UI != null)
            {
                appliedCoin = ApplyCoin(p);
            }

            //死亡事件里已经把它从 applied 里剔掉了，这里仍记录一次也无害（下一轮会被清理）
            applied[p] = (appliedGrowth, appliedCoin);

            p.UI?.UpdateInfos();
        }

        return true;
    }

    /// <summary>
    /// 施加成长值增量，返回**实际**施加的带符号增量（减少保底 1）
    /// </summary>
    private int ApplyGrowth(Plant p)
    {
        if (growthDelta == 0) return 0;

        if (growthDelta < 0)
        {
            //ReduceGrowthTime 返回的是"实际减少了多少"（正数），这里取负号变成带符号增量
            return -p.ReduceGrowthTime(-growthDelta);
        }

        p.growthTime += growthDelta;
        return growthDelta;
    }

    /// <summary>
    /// 施加金币值增量，返回**实际**施加的带符号增量（减少保底 0）
    /// </summary>
    private int ApplyCoin(Plant p)
    {
        if (coinDelta == 0) return 0;

        if (coinDelta < 0)
        {
            //ReduceCoin 返回的是"实际减少了多少"（正数），这里取负号变成带符号增量
            return -p.ReduceCoin(-coinDelta);
        }

        p.coin += coinDelta;   //coin 的 setter 自带保底 0，增加不会碰到下界
        return coinDelta;
    }

    /// <summary>
    /// 还原单株植物（只还原当初实际施加的那部分）
    /// </summary>
    private static void RestoreOne(Plant p, (int growth, int coin) value)
    {
        if (p == null) return;

        //已经死掉的植物不用管
        if (p.UI == null) return;

        p.growthTime -= value.growth;
        p.coin -= value.coin;
        p.UI.UpdateInfos();
    }

    /// <summary>
    /// 还原全部
    /// </summary>
    private void RestoreAll()
    {
        foreach (var kv in applied)
        {
            RestoreOne(kv.Key, kv.Value);
        }
        applied.Clear();
    }
}
