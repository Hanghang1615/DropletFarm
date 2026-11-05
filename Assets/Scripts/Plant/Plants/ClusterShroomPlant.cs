using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 丛菇：蘑菇类，价格4，成长值3，金币值2<br/>
/// <b>成熟时，场上随机 3 个植物各生长 1 次</b>（含自己；不足 3 株时有多少浇多少）
/// </summary>
public class ClusterShroomPlant : Plant
{
    /// <summary>每次成熟让几个植物生长</summary>
    private const int GrowCount = 3;

    public ClusterShroomPlant() : base(name: "丛菇", PlantType.ClusterShroom, growthTime: 3, coin: 2, price: 4)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币，场上随机{GrowCount}个植物生长1次。";

    public override void Maturing()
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
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁成熟/死亡，直接边遍历网格边改动不安全
        List<Plant> candidates = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                candidates.Add(p);
            }
        }

        //随机挑不重复的 GrowCount 株（逐个随机取下标再移除，保证不重复）
        int pick = Mathf.Min(GrowCount, candidates.Count);
        for (int i = 0; i < pick; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Plant target = candidates[index];
            candidates.RemoveAt(index);

            mp.EnqueueWaterPlant(target, WaterSource.Mushroom, this);
        }

        PlantMaturingEventArgs e = new() { plant = this };
        mp.eventAggregator.Publish(ref e);
    }
}