using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 超级花肥：金色品质，价格50，唯一<br/>
/// <b>所有花类植物生长值 -1</b>（保底 1）<br/>
/// <br/>
/// 光环式效果，**持续跟随**：<br/>
/// - 买下时场上已有的花类立即生效；<br/>
/// - 之后新种下 / 变形成的花类也立即生效（订阅 PlantPlanted）；<br/>
/// - 卖掉遗物全部还原（订阅 Deactivate）；<br/>
/// - 季风 / 风滚草会换位，但花类判定不看位置，所以不需要订阅 PlantMoved。<br/>
/// <br/>
/// 实现要点：<br/>
/// - 一律走 <see cref="Plant.ReduceGrowthTime"/>（**成长值保底 1**，并返回**实际减少量**），<br/>
///   用字典记录实际减了多少，还原时按记录加回 —— 这样「本来就只有 1、减了 0」的植物不会被凭空加回去。<br/>
/// - 减少成长值可能让**已有的水突然够用 → 立即成熟**（甚至成熟即死），所以刷新 UI 必须用 `?.`，<br/>
///   并用 refreshing / dirty 做重入保护。
/// </summary>
public class SuperFlowerFertilizerRelic : Relic
{
    /// <summary>
    /// 每株花类减少的成长值
    /// </summary>
    private const int GrowthReduce = 1;

    /// <summary>
    /// 本遗物实际给每株植物减了多少成长值（用于精确还原）
    /// </summary>
    private readonly Dictionary<Plant, int> appliedGrowth = new();

    /// <summary>是否正在重算（减成长值可能连锁成熟/死亡，进而再次请求重算）</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    public SuperFlowerFertilizerRelic() : base(RelicType.SuperFlowerFertilizer, "超级花肥", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"所有花类植物生长值-{GrowthReduce}（最低为1）。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        appliedGrowth.Clear();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);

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
        }

        //卖掉遗物：把成长值加回去（已死的植物不用管）
        List<Plant> keys = new(appliedGrowth.Keys);
        foreach (Plant p in keys)
        {
            if (p == null) continue;

            if (!appliedGrowth.TryGetValue(p, out int value)) continue;

            //已经死了：不还原（Destroy 把 UI 置空）
            if (p.UI == null) continue;

            p.growthTime += value;
            p.UI?.UpdateInfos();
        }
        appliedGrowth.Clear();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物不用还原，直接从记录里移除
        if (e.plant != null) appliedGrowth.Remove(e.plant);

        Refresh();
    }

    /// <summary>
    /// 重算全场花类的成长值减成（可反复调用，结果始终与当前场地一致）
    /// </summary>
    private void Refresh()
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

    private void RefreshOnce()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 当前应该被减成长值的花类
        HashSet<Plant> should = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.SpecialNames == null) continue;
                if (!p.SpecialNames.Contains(SpecialName.Flower)) continue;

                should.Add(p);
            }
        }

        //2) 已经死了 / 已经不是花类的：还原（死了的直接扔记录）
        List<Plant> keys = new(appliedGrowth.Keys);
        foreach (Plant p in keys)
        {
            if (p == null)
            {
                appliedGrowth.Remove(p);
                continue;
            }

            if (p.UI == null)
            {
                appliedGrowth.Remove(p);
                continue;
            }

            if (should.Contains(p)) continue;

            //不再算花类（例如「花之痴迷」被卖掉）：把成长值加回去
            if (appliedGrowth.TryGetValue(p, out int value) && value > 0)
            {
                p.growthTime += value;
                p.UI?.UpdateInfos();
            }

            appliedGrowth.Remove(p);
        }

        //3) 还没减过的花类：减
        foreach (Plant p in should)
        {
            if (p == null || p.UI == null) continue;

            int have = appliedGrowth.TryGetValue(p, out int v) ? v : 0;
            if (have >= GrowthReduce) continue;   //已经减到位

            //ReduceGrowthTime 自带保底 1，并返回实际减少量
            int actual = p.ReduceGrowthTime(GrowthReduce - have);
            appliedGrowth[p] = have + actual;

            p.UI?.UpdateInfos();   //可能已经被「突然够水而成熟」连锁弄死了
        }
    }
}
