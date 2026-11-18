using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蘑菇年轮：蓝色品质，价格35，唯一，菇流派<br/>
/// <b>蘑菇类植物成熟时，自身获取金币数 +1（最多叠 5 层，每天开始时全部重置）</b><br/>
/// <br/>
/// 细节：<br/>
/// - 年轮是「这株蘑菇今天转了几圈」的复利：同一株越熟越值钱，但每天清零，
///   鼓励养固定位置的蘑菇（配蘑菇妈妈/菌毯的连环催熟最疼）。<br/>
/// - 叠层走 <see cref="BuffType.MushroomRingGain"/>（来源 = 本遗物），每层金币 +1，<b>上限 5 层</b>
///   （加之前查当前层数，满了不再加）。<br/>
/// - 重置时机 = <see cref="BeforeOneDayStartEventArgs"/>（一天开始最前面）：先清昨日年轮，
///   当天滋养兑现/番果催熟引发的成熟重新从第 1 层开始叠。<br/>
/// - 卖掉遗物：全场 RemoveAllFrom 一次撤销；蘑菇死亡时 Buff 随植物 Clear 自然消失。<br/>
/// - 杂草/孢子（白色带蘑菇标签）也算蘑菇，正常吃年轮。
/// </summary>
public class MushroomRingRelic : Relic
{
    /// <summary>每株最多叠几层</summary>
    private const int MaxStacks = 5;

    public MushroomRingRelic() : base(RelicType.MushroomRing, "蘑菇年轮", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"蘑菇类植物成熟时，自身金币值+1（最多叠{MaxStacks}层，每天开始时重置）。";

    public override void Activate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Deactivate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        //卖掉遗物：撤销全场年轮
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    /// <summary>新的一天：所有年轮清零（重挂由 OnPlantMaturing 自然完成）</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    /// <summary>遍历场上存活植物（先快照：撤 Buff 可能连锁改金币 → 成熟 / 死亡）</summary>
    private static void ForEachLivingPlant(System.Action<Plant> action)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        List<Plant> snapshot = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                snapshot.Add(p);
            }
        }

        foreach (Plant p in snapshot)
        {
            if (p == null || p.UI == null) continue;

            action(p);
        }
    }

    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        //必须是蘑菇类
        if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Mushroom)) return;

        //已到上限：不再叠（Add 内部会刷 UI，满层时什么都不用做）
        if (p.buffs.GetStack(BuffType.MushroomRingGain, this) >= MaxStacks) return;

        p.buffs.Add(BuffType.MushroomRingGain, this, 1);
    }
}
