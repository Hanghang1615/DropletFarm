using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 「影响其他植物属性」的光环类植物基类（菟丝子、黄金果、龙宫果、臭臭花）<br/>
/// <br/>
/// <b>实现方式：</b>给范围内每株植物挂一层 <see cref="AuraType"/> 对应的 Buff，
/// <c>source</c> 是自己的植物实例。于是：<br/>
/// · 挨着 2 株同类光环植物 → 目标身上 2 条记录、合计 2 层 → 效果翻倍；<br/>
/// · 某株光环植物死亡 → 只 <c>RemoveAllFrom(那一株)</c>，<b>不会误删别的同类给的层数</b>。<br/>
/// <br/>
/// 子类只需要声明三件事：<see cref="AuraType"/>、影响范围（<see cref="CollectTargets"/>）、
/// 过滤条件（<see cref="AcceptTarget"/>）。
/// </summary>
public abstract class AuraPlant : Plant
{
    protected AuraPlant(string name, PlantType type, int growthTime, int coin, int price,
                        int water = 0, Rarity rarity = Rarity.Green)
        : base(name, type, growthTime, coin, price, water, rarity)
    { }

    /// <summary>本植物施加的 Buff 类型</summary>
    protected abstract BuffType AuraType { get; }

    /// <summary>当前正在被自己影响的植物（重算时用来找出「已经离开范围」的那些）</summary>
    private readonly List<Plant> affected = new();

    /// <summary>是否正在重算（改数值可能连锁成熟/死亡，进而再次触发重算）</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    // ==================================================================
    // 子类可覆写
    // ==================================================================

    /// <summary>
    /// 收集范围内的候选植物（默认：上下左右 4 格）<br/>
    /// 需要全场的（龙宫果）覆写它，往 output 里塞所有植物
    /// </summary>
    protected virtual void CollectTargets(HashSet<Plant> output)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        int size = mp.size;
        AddAt(x, y - 1, size, output);
        AddAt(x, y + 1, size, output);
        AddAt(x - 1, y, size, output);
        AddAt(x + 1, y, size, output);
    }

    /// <summary>这只植物是否可以被本光环影响（默认：都可以）。黄金果/龙宫果只影响果类</summary>
    protected virtual bool AcceptTarget(Plant p) => true;

    /// <summary>自己是否也在范围内（默认：不在）。龙宫果要影响「全场果类」，包含自己</summary>
    protected virtual bool IncludeSelf => false;

    // ==================================================================
    // 生命周期
    // ==================================================================

    public override void Summon()
    {
        var agg = MainPlaying.Instance?.eventAggregator;
        if (agg == null) return;

        //场地一变就要重算：新种下 / 死亡 / 被移走（季风、风滚草）
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnMoved);
        //流派标签变了（「我全都要」补/撤果类标签）也要重算
        agg.Subscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        Refresh();
    }

    public override void Destroy()
    {
        var agg = MainPlaying.Instance?.eventAggregator;
        if (agg != null)
        {
            agg.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);
            agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
            agg.Unsubscribe<PlantMovedEventArgs>(OnMoved);
            agg.Unsubscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);
        }

        //把自己给别人的层数全部撤掉（只撤 source == this 的，别株同类的不受影响）
        RemoveAllMyBuffs();

        base.Destroy();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e) => Refresh();

    // ==================================================================
    // 重算
    // ==================================================================

    /// <summary>
    /// 重算影响范围（带重入保护，迭代到稳定而不是递归）<br/>
    /// 改数值可能让植物立刻成熟甚至死亡，进而又触发本方法，所以不能直接递归
    /// </summary>
    protected void Refresh()
    {
        if (refreshing)
        {
            dirty = true;
            return;
        }

        refreshing = true;
        try
        {
            const int maxPass = 8;   //防御性上限，避免极端连锁死循环
            int pass = 0;

            do
            {
                dirty = false;
                RefreshOnce();
            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }
    }

    /// <summary>
    /// 算出「现在应该影响谁」，然后：
    /// 还在范围内的补上自己的层数、已经离开的撤掉自己的层数
    /// </summary>
    private void RefreshOnce()
    {
        //自己已经死了就不再施加
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 当前应该影响的
        var should = new HashSet<Plant>();
        CollectTargets(should);

        //过滤：死了的 / 自己（除非 IncludeSelf）/ 不满足条件的
        var valid = new HashSet<Plant>();
        foreach (Plant p in should)
        {
            if (p == null || p.UI == null) continue;
            if (p == this && !IncludeSelf) continue;
            if (!AcceptTarget(p)) continue;

            valid.Add(p);
        }

        //2) 离开范围的：把自己给的层数撤掉
        for (int i = affected.Count - 1; i >= 0; i--)
        {
            Plant p = affected[i];
            if (p != null && p.UI != null && valid.Contains(p)) continue;

            //p 已经死了就不用管（它的 BuffManager 会随 Destroy 一起清掉）
            if (p != null && p.UI != null) p.buffs.RemoveAllFrom(this);

            affected.RemoveAt(i);
        }

        //3) 范围内的：补上自己的一层
        foreach (Plant p in valid)
        {
            if (affected.Contains(p)) continue;

            //⚠ Add 里会检查「水够就成熟」，植物可能当场死亡（如金币归 0 的狗尾草）
            p.buffs.Add(AuraType, this, 1);
            affected.Add(p);
            p.UI?.UpdateInfos();
        }
    }

    /// <summary>把一个坐标处的活植物放进 output（越界自动跳过）</summary>
    private void AddAt(int nx, int ny, int size, HashSet<Plant> output)
    {
        if (nx < 0 || nx >= size || ny < 0 || ny >= size) return;

        Plant p = MainPlaying.Instance.plants[ny][nx];
        if (p == null || p.UI == null || p == this) return;

        output.Add(p);
    }

    /// <summary>
    /// 撤掉自己施加给所有植物的层数（自己死亡时调用）<br/>
    /// <b>只按 source 精确撤销</b>，所以别的同类植物给同一株挂的层数不会被带走
    /// </summary>
    private void RemoveAllMyBuffs()
    {
        for (int i = 0; i < affected.Count; i++)
        {
            Plant p = affected[i];
            if (p == null || p.UI == null) continue;

            p.buffs.RemoveAllFrom(this);
            p.UI.UpdateInfos();
        }

        affected.Clear();
    }
}
