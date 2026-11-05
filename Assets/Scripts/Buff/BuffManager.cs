using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 每株植物各有一个的 Buff 管理器<br/>
/// <br/>
/// <b>职责：</b>只做 Buff 的生命周期与层数记账——
/// 什么时候加、什么时候减、什么时候到期、按来源撤销。<br/>
/// <b>数值计算不在这里</b>：Buff 自己往 <see cref="Plant.coin"/> /
/// <see cref="Plant.growthTime"/> 这些 <see cref="Data"/> 的加成层里写，
/// 由 <see cref="Data.Value"/> 统一算出最终值。<br/>
/// <br/>
/// <b>层数可以为负</b>，负层就是减益。
/// </summary>
public class BuffManager
{
    private readonly Plant owner;

    /// <summary>
    /// 类型 → 该类型下的施加记录<br/>
    /// 「同一个来源」占一条，各自记自己的层数——这样 <see cref="RemoveAllFrom"/> 才能精确撤销<br/>
    /// 对外看到的层数是这些条目的总和
    /// </summary>
    private readonly Dictionary<BuffType, List<Buff>> table = new();

    /// <summary>
    /// 为 true 时不做「水够就立即成熟」的检查<br/>
    /// 只在 <see cref="Clear"/>（植物正在被销毁）期间打开——那时再结算一次成熟是不对的
    /// </summary>
    private bool suppressMatureCheck;

    /// <summary>
    /// 静默层数：&gt;0 时不向外发 <see cref="BuffAddedEventArgs"/> / <see cref="BuffRemovedEventArgs"/>，
    /// 也不刷 UI、不检查成熟<br/>
    /// <br/>
    /// 专给<b>内部搬移一层 Buff 到另一种类型</b>用（如遗物「辐射」把滋养和娇贵互换）：
    /// 那是同一个效果换了名字，并不是「旧的没了、新的来了」，发事件会被寒兰之类的订阅者
    /// 误认为「有植物的滋养被移除」从而凭空多拿一层。
    /// </summary>
    private int silentDepth;

    /// <summary>当前是否处于静默区（内部搬移中）</summary>
    public bool IsSilent => silentDepth > 0;

    public BuffManager(Plant owner)
    {
        this.owner = owner;
    }

    /// <summary>所属植物</summary>
    public Plant Owner => owner;

    // ==================================================================
    // 查询
    // ==================================================================

    /// <summary>某类型的总层数（正=增益，负=减益，0=没有）</summary>
    public int GetStack(BuffType type)
    {
        if (!table.TryGetValue(type, out List<Buff> list) || list == null) return 0;

        int sum = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) sum += list[i].stack;
        }
        return sum;
    }

    /// <summary>当前是否有某类型且层数不为 0</summary>
    public bool Has(BuffType type) => GetStack(type) != 0;

    /// <summary>
    /// 某类型下、<b>某个来源</b>单独占的层数（没有就是 0）<br/>
    /// 光环式遗物重算时用它按差值增减（同一类型可能有多个遗物实例在施加）
    /// </summary>
    public int GetStack(BuffType type, object source)
    {
        Buff entry = FindEntry(type, source);
        return entry == null ? 0 : entry.stack;
    }

    /// <summary>当前是否一个 Buff 都没有</summary>
    public bool IsEmpty => table.Count == 0;

    /// <summary>当前 Buff 总条数（调试 / UI 用）</summary>
    public int Count
    {
        get
        {
            int n = 0;
            foreach (var kv in table)
            {
                if (kv.Value != null) n += kv.Value.Count;
            }
            return n;
        }
    }

    /// <summary>
    /// 是否有一个「净数值不为 0」的 Buff（Buff 面板要不要显示的判据）
    /// </summary>
    public bool HasVisibleEffect
    {
        get
        {
            foreach (var kv in table)
            {
                List<Buff> list = kv.Value;
                if (list == null) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    Buff b = list[i];
                    if (b != null && b.TotalValue != 0) return true;
                }
            }
            return false;
        }
    }

    /// <summary>增益颜色（绿）</summary>
    public const string GoodColorHex = "#00C853";

    /// <summary>减益颜色（红）</summary>
    public const string BadColorHex = "#E53935";

    /// <summary>
    /// 把当前所有 Buff 拼成给玩家看的多行文本（追加到 <paramref name="sb"/>）<br/>
    /// <b>按 BuffType 聚合</b>：同类型的多个来源合并成一行
    /// </summary>
    public void BuildDescription(System.Text.StringBuilder sb)
    {
        if (sb == null || table.Count == 0) return;

        foreach (var kv in table)
        {
            List<Buff> list = kv.Value;
            if (list == null || list.Count == 0) continue;

            //同类型汇总：净数值 + 总层数 + 取一条当作文案样板（同类型的文案是一样的）
            int value = 0;
            int layers = 0;
            Buff sample = null;

            for (int i = 0; i < list.Count; i++)
            {
                Buff b = list[i];
                if (b == null) continue;

                value += b.TotalValue;
                layers += b.stack;
                if (sample == null) sample = b;
            }

            if (sample == null || value == 0) continue;

            if (sb.Length > 0) sb.Append('\n');
            sb.Append(sample.GetPanelText(layers));
        }
    }

    // ==================================================================
    // 添加
    // ==================================================================

    /// <summary>
    /// 给该植物加一个 Buff<br/>
    /// 同类型 + 同来源 → 累加到它自己那一条上；同类型 + 不同来源 → 新增一条，互不影响
    /// </summary>
    /// <param name="type">Buff 类型</param>
    /// <param name="source">施加者（遗物 / 灾难 / 植物实例），null 表示系统</param>
    /// <param name="layers">加多少层，<b>可为负</b>（负=减益）。默认 1</param>
    /// <returns>是否添加成功（被事件否决时返回 false）</returns>
    public bool Add(BuffType type, object source = null, int layers = 1)
    {
        if (layers == 0) return false;

        //已经死了的植物不再挂 Buff（UI 为 null 说明正在/已经被销毁）
        if (owner == null || owner.UI == null) return false;

        Buff entry = FindEntry(type, source);
        bool isNew = entry == null;

        if (isNew)
        {
            entry = BuffFactory.Create(type);
            if (entry == null) return false;

            //⚠ type 必须写进去：Buff 自己要用它（如滋养调 buffs.RemoveAll(type)）
            entry.type = type;
            entry.owner = owner;
            entry.source = source;
            entry.stack = layers;
        }
        else
        {
            entry.stack += layers;
        }

        //先发事件（订阅者可以置 success=false 否决）；被否决就回滚，什么都不改
        if (!PublishAdded(entry, success: true))
        {
            if (isNew) return false;
            entry.stack -= layers;
            return false;
        }

        if (isNew)
        {
            if (!table.TryGetValue(type, out List<Buff> list))
            {
                list = new List<Buff>(2);
                table[type] = list;
            }
            list.Add(entry);
        }

        //净层数归零 = 这条记录已经没有意义（例如 -3 再加 +3）
        if (entry.stack == 0)
        {
            RemoveEntry(type, entry);
            FinishRemove(new List<Buff> { entry });
            return true;
        }

        //层数变了，让 Buff 把新层数同步到 Data 里
        entry.ApplyToStats(owner);
        NotifyStatsChanged();
        return true;
    }

    /// <summary>
    /// 把两种 Buff 的<b>层数互换</b>（滋养 ⇄ 娇贵 这类同等级的状态交换）<br/>
    /// <br/>
    /// <b>为什么不能只改 stack</b>：表里存的是 <see cref="Buff"/> 实例，子类决定了行为和面板文案。
    /// 只换数值会出现「挂着一个滋养实例、实际行为是娇贵」的状态。所以必须删旧建新。
    /// <br/>
    /// <b>删旧建新会走 Add / RemoveAll，所以全程包在静默区里</b>：
    /// 不发添加/移除事件、不刷 UI、不触发「水够就成熟」（否则换到一半宿主可能当场成熟甚至死掉）。<br/>
    /// 结束后统一刷一次 UI。
    /// <br/>
    /// ⚠️ <b>来源会被抹平</b>（重建时统一 <c>source = null</c>）：
    /// 所以只能用在滋养 / 娇贵这种「存在宿主身上、不需要按来源精确撤销」的 Buff 上。
    /// </summary>
    /// <param name="a">第一种 Buff 类型</param>
    /// <param name="b">第二种 Buff 类型</param>
    /// <returns>是否真的互换了（两边都为 0 时不做事，返回 false）</returns>
    public bool SwapLayers(BuffType a, BuffType b)
    {
        if (a == b) return false;

        int layersA = GetStack(a);
        int layersB = GetStack(b);

        //两边都没有：什么都不用做
        if (layersA == 0 && layersB == 0) return false;

        //⚠ 连「水够就成熟」一起关掉：Add 结尾会调 NotifyStatsChanged，
        //万一这株植物水恰好够了，就会在互换中途成熟（甚至死亡），后面的步骤全部落空
        bool oldMature = suppressMatureCheck;
        suppressMatureCheck = true;
        silentDepth++;

        try
        {
            //先把两边的现有条目全清掉（只清有内容的那侧）
            if (layersA != 0) RemoveAll(a);
            if (layersB != 0) RemoveAll(b);

            //再按互换后的层数重建；为 0 的那侧不建，自然就是「没有这个 Buff」
            if (layersB != 0) Add(a, null, layersB);
            if (layersA != 0) Add(b, null, layersA);
        }
        finally
        {
            silentDepth--;
            suppressMatureCheck = oldMature;
        }

        //静默区已退出，这里才会真的刷 UI 并检查成熟
        NotifyStatsChanged();
        return true;
    }

    // ==================================================================
    // 移除
    // ==================================================================

    /// <summary>
    /// 减少若干层；减到 0 层时该记录会被移除<br/>
    /// 按「后加的先减」顺序扣减
    /// </summary>
    /// <param name="type">Buff 类型</param>
    /// <param name="layers">减多少层（正数）。默认 1</param>
    /// <returns>是否真的减掉了（类型不存在时返回 false）</returns>
    public bool Remove(BuffType type, int layers = 1)
    {
        if (layers <= 0) return false;
        if (!table.TryGetValue(type, out List<Buff> list) || list == null) return false;

        List<Buff> removed = null;
        int remaining = layers;

        //从后往前减；先快照避免边遍历边改
        Buff[] snapshot = list.ToArray();

        for (int i = snapshot.Length - 1; i >= 0 && remaining > 0; i--)
        {
            Buff b = snapshot[i];
            if (b == null) continue;

            int take = Mathf.Min(remaining, Mathf.Abs(b.stack));
            if (take <= 0) continue;

            //往 0 的方向减（负层就是加回去）
            b.stack -= b.stack > 0 ? take : -take;
            remaining -= take;

            if (b.stack == 0)
            {
                RemoveEntry(type, b);
                (removed ??= new List<Buff>()).Add(b);
            }
            else
            {
                //还有剩，把新层数同步给 Data
                b.ApplyToStats(owner);
            }
        }

        if (removed != null) FinishRemove(removed);
        else NotifyStatsChanged();

        return true;
    }

    /// <summary>把某类型的所有来源整条移除（含负数层）</summary>
    public bool RemoveAll(BuffType type)
    {
        if (!table.TryGetValue(type, out List<Buff> list) || list == null) return false;

        List<Buff> removed = new(list);
        table.Remove(type);

        FinishRemove(removed);
        return true;
    }

    /// <summary>
    /// 撤销某个来源施加的全部 Buff（<b>卖遗物 / 灾难结束 / 来源植物死亡时的唯一入口</b>）<br/>
    /// 返回被撤销的条数
    /// </summary>
    public int RemoveAllFrom(object source)
    {
        if (source == null) return 0;

        List<Buff> removed = null;

        foreach (var kv in table)
        {
            List<Buff> list = kv.Value;
            if (list == null) continue;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                Buff b = list[i];
                if (b == null || !ReferenceEquals(b.source, source)) continue;

                list.RemoveAt(i);
                (removed ??= new List<Buff>()).Add(b);
            }
        }

        if (removed == null) return 0;

        PruneEmptyTypes();
        FinishRemove(removed);
        return removed.Count;
    }

    /// <summary>
    /// 清空全部 Buff（植物死亡时调用）<br/>
    /// <b>⚠ 必须在 <see cref="Plant.UI"/> 被置空之前调</b><br/>
    /// <b>⚠ 期间会抑制「水够就立即成熟」的检查</b>：植物正在被移除，不能再结算一次成熟
    /// </summary>
    public void Clear()
    {
        if (table.Count == 0) return;

        List<Buff> all = new(Count);
        foreach (var kv in table)
        {
            if (kv.Value != null) all.AddRange(kv.Value);
        }
        table.Clear();

        suppressMatureCheck = true;
        try
        {
            FinishRemove(all);
        }
        finally
        {
            suppressMatureCheck = false;
        }
    }

    /// <summary>
    /// 移除所有 <see cref="Buff.ClearOnMature"/> 为 true 的 Buff（植物成熟后调用）<br/>
    /// 目前只有喇叭花增益属于这一类。
    /// </summary>
    public void RemovePerMature()
    {
        List<Buff> expired = null;

        foreach (var kv in table)
        {
            List<Buff> list = kv.Value;
            if (list == null) continue;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                Buff b = list[i];
                if (b == null || !b.ClearOnMature) continue;

                list.RemoveAt(i);
                (expired ??= new List<Buff>()).Add(b);
            }
        }

        if (expired == null) return;

        PruneEmptyTypes();
        FinishRemove(expired);
    }

    // ==================================================================
    // Buff 自己的时机回调（由 Plant / MainPlaying 驱动）
    // ==================================================================

    /// <summary>
    /// <b>每天开始时</b>调一次：通知每个 Buff 的 <see cref="Buff.OnDayStart"/>（滋养这类效果）<br/>
    /// 先快照再遍历：回调里可能加/减 Buff（甚至让宿主成熟、死亡）
    /// </summary>
    public void NotifyDayStart()
    {
        if (table.Count == 0) return;

        List<Buff> snapshot = TakeSnapshot();

        for (int i = 0; i < snapshot.Count; i++)
        {
            Buff b = snapshot[i];
            if (b == null) continue;

            //前一个回调可能已经把宿主弄死了
            if (owner == null || owner.UI == null) break;

            b.OnDayStart(owner);
        }

        ReleaseSnapshot();
    }

    /// <summary>
    /// 宿主<b>成功生长一次</b>后调一次：通知每个 Buff 的 <see cref="Buff.OnOwnerGrew"/>（娇贵这类效果）
    /// </summary>
    /// <param name="water">本次生长的水来源</param>
    public void NotifyOwnerGrew(WaterSource water)
    {
        if (table.Count == 0) return;

        List<Buff> snapshot = TakeSnapshot();

        for (int i = 0; i < snapshot.Count; i++)
        {
            Buff b = snapshot[i];
            if (b == null) continue;

            if (owner == null || owner.UI == null) break;

            b.OnOwnerGrew(owner, water);
        }

        ReleaseSnapshot();
    }

    // ==================================================================
    // 快照缓冲池
    // ==================================================================

    /// <summary>
    /// 按嵌套深度复用的快照列表（下标 = 深度）<br/>
    /// <b>为什么不用 <c>new List</c>：</b>一次浇水风暴会调 <see cref="NotifyOwnerGrew"/> 几百次，
    /// 每次分配一个 List 很浪费；而回调里又可能重入（成长→成熟→又成长），所以按深度分层。
    /// </summary>
    private readonly List<List<Buff>> snapshotPool = new();

    /// <summary>当前快照嵌套深度</summary>
    private int snapshotDepth;

    /// <summary>取一块填好全部 Buff 的快照（用完必须调 <see cref="ReleaseSnapshot"/>）</summary>
    private List<Buff> TakeSnapshot()
    {
        while (snapshotPool.Count <= snapshotDepth)
        {
            snapshotPool.Add(new List<Buff>(8));
        }

        List<Buff> snapshot = snapshotPool[snapshotDepth];
        snapshot.Clear();

        foreach (var kv in table)
        {
            if (kv.Value != null) snapshot.AddRange(kv.Value);
        }

        snapshotDepth++;
        return snapshot;
    }

    /// <summary>归还快照（只减深度，不清内容：下次 TakeSnapshot 会 Clear）</summary>
    private void ReleaseSnapshot()
    {
        if (snapshotDepth > 0) snapshotDepth--;
    }

    /// <summary>
    /// 清掉「来源植物已经死亡」的 Buff（兜底，防止订阅泄漏）<br/>
    /// 遗物 / 灾难作为来源时，由它们自己在 Deactivate / End 里调 <see cref="RemoveAllFrom"/>
    /// </summary>
    public void RemoveDeadSources()
    {
        List<Buff> dead = null;

        foreach (var kv in table)
        {
            List<Buff> list = kv.Value;
            if (list == null) continue;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                Buff b = list[i];
                if (b == null) continue;

                //永恒 Buff（永久加成）不受来源死亡影响
                if (b.isEternal) continue;

                //只处理「来源是植物」：植物死了（UI 被置空）就该撤销
                if (!(b.source is Plant srcPlant)) continue;
                if (srcPlant.UI != null) continue;

                list.RemoveAt(i);
                (dead ??= new List<Buff>()).Add(b);
            }
        }

        if (dead == null) return;

        PruneEmptyTypes();
        FinishRemove(dead);
    }

    // ==================================================================
    // 内部工具
    // ==================================================================

    /// <summary>找某类型下、由某来源施加的那一条（没有则 null）</summary>
    private Buff FindEntry(BuffType type, object source)
    {
        if (!table.TryGetValue(type, out List<Buff> list) || list == null) return null;

        for (int i = 0; i < list.Count; i++)
        {
            Buff b = list[i];
            if (b == null) continue;
            if (ReferenceEquals(b.source, source)) return b;
        }

        return null;
    }

    /// <summary>从表里摘掉某一条记录（不调收尾，由调用方决定时机）</summary>
    private void RemoveEntry(BuffType type, Buff buff)
    {
        if (!table.TryGetValue(type, out List<Buff> list) || list == null) return;

        list.Remove(buff);
        if (list.Count == 0) table.Remove(type);
    }

    /// <summary>把已经空了类型的列表清掉</summary>
    private void PruneEmptyTypes()
    {
        if (table.Count == 0) return;

        List<BuffType> empty = null;
        foreach (var kv in table)
        {
            if (kv.Value == null || kv.Value.Count == 0)
            {
                (empty ??= new List<BuffType>()).Add(kv.Key);
            }
        }

        if (empty == null) return;
        for (int i = 0; i < empty.Count; i++) table.Remove(empty[i]);
    }

    /// <summary>
    /// 一批 Buff 被摘掉之后的收尾：把贡献从 Data 里清掉 → 发移除事件 → 刷 UI
    /// </summary>
    private void FinishRemove(List<Buff> removed)
    {
        if (removed != null)
        {
            for (int i = 0; i < removed.Count; i++)
            {
                Buff b = removed[i];
                if (b == null) continue;

                b.ClearStats(owner);
                PublishRemoved(b);
            }
        }

        NotifyStatsChanged();
    }

    /// <summary>
    /// 重新计算「依赖其它 Buff 层数」的效果（<see cref="Buff.DependsOnOtherBuffs"/>）<br/>
    /// <br/>
    /// <b>由 <see cref="NotifyStatsChanged"/> 统一触发</b>，也就是说本植物任何 Buff 增删、
    /// 改层、层数互换（辐射）之后都会重算一遍 —— 不需要各个效果自己订阅事件。<br/>
    /// ⚠ 先快照再重算：重算可能改金币 → 连锁弄死植物（狗尾草归零枯死）→ 清空 table
    /// </summary>
    private void RefreshDependentStats()
    {
        if (silentDepth > 0) return;
        if (table.Count == 0) return;

        List<Buff> dependents = null;

        foreach (var kv in table)
        {
            List<Buff> list = kv.Value;
            if (list == null) continue;

            for (int i = 0; i < list.Count; i++)
            {
                Buff b = list[i];
                if (b == null || !b.DependsOnOtherBuffs) continue;

                (dependents ??= new List<Buff>(2)).Add(b);
            }
        }

        if (dependents == null) return;

        for (int i = 0; i < dependents.Count; i++)
        {
            Buff b = dependents[i];
            if (b == null) continue;

            //上一个重算可能已经连锁把植物弄死了
            if (owner == null || owner.UI == null) return;

            b.ApplyToStats(owner);
        }
    }

    /// <summary>
    /// 数值变了之后的统一收尾：刷新格子 UI + 检查「水是否已经够了，该立即成熟」<br/>
    /// <br/>
    /// <b>为什么要检查成熟：</b>Buff 减了成长值之后，玩家早先浇的水可能已经够了，
    /// 不立刻成熟就会拖到下一次浇水（旧 StatAura 走 ReduceGrowthTime 时是立即成熟的）<br/>
    /// <br/>
    /// ⚠ 成熟会反过来清「本次成熟」类 Buff（再次进入本方法），不过那时 <see cref="Plant.water"/>
    /// 已经被清零，条件必然不成立，不会无限递归。
    /// </summary>
    private void NotifyStatsChanged()
    {
        //静默区（互换层数）里不刷 UI、不结算成熟，出了静默区再由调用方统一刷一次
        if (silentDepth > 0) return;

        //依赖其它 Buff 层数的效果（珍贵标本 / 混合养料）要在这里重算
        RefreshDependentStats();

        //⚠ Data 的 OnChanged 可能已经连锁把植物弄死（UI 置空），所以必须用 ?.
        owner?.UI?.UpdateInfos();

        if (suppressMatureCheck) return;

        owner?.CheckMatureAfterGrowthTimeReduced();
    }

    /// <summary>
    /// 发布「Buff 被添加」事件<br/>
    /// 返回最终的成功标记：订阅者可以把 <c>args.success</c> 置 false 来否决本次添加（预留接口）
    /// </summary>
    private bool PublishAdded(Buff buff, bool success)
    {
        //静默区：不对外公布（同一次交换里的「删旧建新」不是真的加/减）
        if (silentDepth > 0) return success;

        var mp = MainPlaying.Instance;
        if (mp == null) return success;

        if (buff != null) buff.owner = owner;

        BuffAddedEventArgs e = new()
        {
            buff = buff,
            plant = owner,
            source = buff?.source,
            success = success,
        };

        mp.eventAggregator.Publish(ref e);
        return e.success;
    }

    /// <summary>发布「Buff 被移除」事件（<b>不可否决</b>，只用于通知）</summary>
    private void PublishRemoved(Buff buff)
    {
        //静默区：不对外公布（同一次交换里的「删旧建新」不是真的加/减）
        if (silentDepth > 0) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        BuffRemovedEventArgs e = new()
        {
            buff = buff,
            plant = owner,
            source = buff?.source,
        };

        mp.eventAggregator.Publish(ref e);
    }
}
