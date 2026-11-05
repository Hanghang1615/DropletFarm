using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 番果：果类，绿色品质，价格10，成长值4，金币值5<br/>
/// 每天开始时，本列其他植物立刻成熟一次
/// </summary>
public class ColumnFruitPlant : Plant
{
    public ColumnFruitPlant() : base(name: "番果", PlantType.ColumnFruit, growthTime: 4, coin: 5, price: 10, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。每天开始时，本列其他植物立刻成熟。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        base.Destroy();
    }

    /// <summary>
    /// 每天开始：本列其他植物立刻成熟
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        //连锁里可能已经被铲掉了
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：成熟会连锁引发别人的成熟/死亡/变形，直接遍历网格不安全
        List<Plant> targets = new();
        for (int ny = 0; ny < mp.size; ny++)
        {
            if (ny == y) continue;   //排除自己

            Plant p = mp.plants[ny][x];
            if (p == null || p.UI == null) continue;

            targets.Add(p);
        }

        foreach (Plant p in targets)
        {
            //前面的成熟可能已经把它弄死了（甚至把自己也连带弄死）
            if (p == null || p.UI == null) continue;

            //一天最多成熟到今日本植物的上限，已经到上限就不再触发（与 WaterOnce 的判定保持一致）
            if (p.MatureCount >= p.MatureLimitPerDay) continue;

            //报告：记成「果柱直接催熟了这株」
            GameStats.TrackForcedMaturity(this, p, p.Maturing);
        }
    }
}
