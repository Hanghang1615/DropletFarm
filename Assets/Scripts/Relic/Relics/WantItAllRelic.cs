using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 我全都要：金色品质，价格75，唯一<br/>
/// <b>中间四格（2×2）的植物被视为所有类型</b>（蘑菇 / 花 / 草 / 果）<br/>
/// <br/>
/// 实现方式参考「花之痴迷」：给范围内的植物补上四个流派标签，卖掉时只撤掉自己补的那部分
/// （植物本身自带的标签不动）。<br/>
/// <br/>
/// 和花之痴迷的区别（也是本遗物的难点）：<br/>
/// - <b>只影响固定格子</b>，所以必须处理植物进出这个区域：种植、死亡、季风/风滚草移动。<br/>
///   用 <see cref="Refresh"/> 全场重算：该有标签的补、跑出去/死掉的撤，幂等。<br/>
/// - 逐个植物记录**本遗物实际补了哪几个标签**（<see cref="tagged"/>），撤的时候只撤这些，
///   避免把植物本来就有的流派标签误删。<br/>
/// - 标签变化会让黄金草/金针菇/花蜜罐等遗物的收益立刻变，所以每次改完标签都发布
///   <see cref="PlantSpecialNameChangedEventArgs"/>，让那些持续型效果自己重算。
/// </summary>
public class WantItAllRelic : Relic
{
    /// <summary>
    /// 每株被本遗物补过标签的植物 → **本遗物实际补了哪几个标签**（撤的时候只撤这些）
    /// </summary>
    private readonly Dictionary<Plant, HashSet<SpecialName>> tagged = new();

    /// <summary>是否正在重算（标签变化可能连锁改变遗物收益 → 金币变化 → 植物死亡 → 再次请求重算）</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    /// <summary>
    /// 「所有类型」包含的流派标签<br/>
    /// 直接取 <see cref="Tribes.AllSpecialNames"/>：以后加新流派会自动跟上
    /// </summary>
    private static readonly System.Collections.Generic.IReadOnlyList<SpecialName> AllTribes
        = Tribes.AllSpecialNames;

    public WantItAllRelic() : base(RelicType.WantItAll, "我全都要", 75, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => "中间四格植物被视为所有类型。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        tagged.Clear();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnMoved);

        Refresh();
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;
        if (mp != null)
        {
            var agg = mp.eventAggregator;
            agg.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);
            agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
            agg.Unsubscribe<PlantMovedEventArgs>(OnMoved);
        }

        //只撤自己补的标签
        List<Plant> changed = new();

        foreach (var kv in tagged)
        {
            Plant p = kv.Key;
            if (p == null || p.SpecialNames == null) continue;

            foreach (var name in kv.Value) p.SpecialNames.Remove(name);

            p.UI?.UpdateInfos();
            changed.Add(p);
        }

        tagged.Clear();

        //撤了标签，依赖流派的持续型效果要重算
        PublishChanged(changed);

        mp?.UpdateUIs();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物不用还原标签，直接从记录里移除，避免残留引用
        if (e.plant != null) tagged.Remove(e.plant);

        //空出来的格子可能让别的植物成为中心四格？不会，但保持幂等重算更安全
        Refresh();
    }

    /// <summary>
    /// 重算中间四格的标签（可反复调用，结果始终与当前场地一致）
    /// </summary>
    private void Refresh()
    {
        if (refreshing)
        {
            dirty = true;
            return;
        }

        refreshing = true;

        //收集本次真正被改过标签的植物，循环结束后统一广播
        HashSet<Plant> changed = new();

        try
        {
            const int maxPass = 8;   //防御性上限，避免极端连锁死循环
            int pass = 0;

            do
            {
                dirty = false;
                RefreshOnce(changed);
            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }

        //标签变了：黄金草/金针菇/发光果/巨大果实/超级花肥等持续型效果要自己重算
        PublishChanged(changed);
    }

    /// <summary>广播「这些植物的流派标签被改过了」</summary>
    private static void PublishChanged(ICollection<Plant> changed)
    {
        if (changed == null || changed.Count == 0) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        PlantSpecialNameChangedEventArgs e = new() { plants = new List<Plant>(changed) };
        mp.eventAggregator.Publish(ref e);
    }

    private void RefreshOnce(HashSet<Plant> changed)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 当前应该带标签的植物（中间四格里的存活植物）
        HashSet<Plant> shouldTag = new();
        CollectCenterPlants(mp, shouldTag);

        //2) 已经不在中心 / 已经死掉的：撤掉本遗物补的标签
        List<Plant> keys = new(tagged.Keys);
        foreach (Plant p in keys)
        {
            if (p == null)
            {
                tagged.Remove(p);
                continue;
            }

            //已经死了：只清记录，不碰 SpecialNames
            if (p.UI == null)
            {
                tagged.Remove(p);
                continue;
            }

            if (shouldTag.Contains(p)) continue;

            //跑出中心了：撤掉我们补的标签
            if (tagged.TryGetValue(p, out var added))
            {
                foreach (var name in added) p.SpecialNames.Remove(name);
                tagged.Remove(p);

                p.UI?.UpdateInfos();
                if (added.Count > 0) changed.Add(p);
            }
        }

        //3) 中心里还没被补过的：补上四个流派标签
        foreach (Plant p in shouldTag)
        {
            if (p == null || p.UI == null || p.SpecialNames == null) continue;
            if (tagged.ContainsKey(p)) continue;

            HashSet<SpecialName> added = new();

            foreach (var name in AllTribes)
            {
                //本来就是该流派的：不算我们补的，撤的时候也不能删
                if (p.SpecialNames.Add(name)) added.Add(name);
            }

            tagged[p] = added;

            p.UI?.UpdateInfos();
            if (added.Count > 0) changed.Add(p);
        }
    }

    /// <summary>
    /// 把「中间四格」里的存活植物收集起来<br/>
    /// 4×4 网格下中间四格 = x∈{1,2}, y∈{1,2}；其它尺寸按中间两行两列取（并夹到界内）
    /// </summary>
    private static void CollectCenterPlants(MainPlaying mp, HashSet<Plant> output)
    {
        int lo = (mp.size - 1) / 2;
        int hi = Mathf.Min(lo + 1, mp.size - 1);

        for (int y = lo; y <= hi; y++)
        {
            for (int x = lo; x <= hi; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                output.Add(p);
            }
        }
    }
}
