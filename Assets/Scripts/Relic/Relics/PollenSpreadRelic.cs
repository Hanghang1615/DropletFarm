using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花粉传播：蓝色品质，价格30，唯一，花流派<br/>
/// <b>花类植物成熟时，其上下左右 4 格植物各有 75% 概率生长 1 次</b><br/>
/// <br/>
/// 细节：<br/>
/// - 花流的「回边」遗物：花此前只有线性叠币（小蜜蜂/花海/金银花），这张让
///   花成熟能带动周围生长，金银花/喇叭花这类「按成熟次数结算」的收益被放大。<br/>
/// - 四周 = 上下左右 4 格（同茁壮成长 / 腐殖土口径），<b>不限标签</b>，任何植物都可能被吹到。<br/>
/// - 每株独立掷 75%：4 格全中的概率 31%，期望 3 株；概率 &lt; 1 保证连锁天然衰减，不会失控。<br/>
/// - 生长用 `WaterOnce(WaterSource.None)`（不算玩家浇水，不触发潮湿蘑菇等）。<br/>
/// - 必须先快照再遍历：生长会连锁成熟/死亡。<br/>
/// - 只响应花标签（「花之痴迷」把全场视为花后，全场成熟都会传粉——这是两张蓝花遗物凑齐的合法上限）。
/// </summary>
public class PollenSpreadRelic : Relic
{
    /// <summary>每株邻居被吹到的概率</summary>
    private const float GrowChance = 0.75f;

    public PollenSpreadRelic() : base(RelicType.PollenSpread, "花粉传播", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"花类植物成熟时，四周植物各有{Mathf.RoundToInt(GrowChance * 100f)}%概率生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        Plant flower = e.plant;
        if (flower == null || flower.UI == null) return;

        //必须是花类（含被「花之痴迷」「我全都要」补上花标签的）
        if (flower.SpecialNames == null || !flower.SpecialNames.Contains(SpecialName.Flower)) return;

        //Get4Neighbors 返回的是新 List（快照），但元素可能在连锁里死掉，逐个再确认
        List<Plant> neighbors = flower.Get4Neighbors();
        if (neighbors == null || neighbors.Count == 0) return;

        foreach (Plant p in neighbors)
        {
            if (p == null || p.UI == null) continue;

            if (Random.value >= GrowChance) continue;

            p.WaterOnce(WaterSource.None, this);
        }
    }
}
