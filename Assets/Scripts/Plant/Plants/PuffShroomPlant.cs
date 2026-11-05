using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小喷菇：蘑菇类，价格4，成长值2，金币值2<br/>
/// <b>成熟时，上下左右 4 格植物中随机 2 株各生长 1 次</b>（不足 2 株时有多少浇多少）
/// </summary>
public class PuffShroomPlant : Plant
{
    /// <summary>每次成熟让几个邻居生长</summary>
    private const int GrowCount = 2;

    public PuffShroomPlant() : base(name: "小喷菇", PlantType.PuffShroom, growthTime: 2, coin: 2, price: 4)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }
    public override string Description => $"成熟时获得{coin}金币，上下左右4格植物中的随机{GrowCount}个植物各生长1次。";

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

        List<Plant> neighbors = Get4Neighbors();
        if (neighbors.Count > 0)
        {
            //随机挑不重复的 GrowCount 株（逐个随机取下标再移除）
            int pick = Mathf.Min(GrowCount, neighbors.Count);
            for (int i = 0; i < pick; i++)
            {
                int index = Random.Range(0, neighbors.Count);
                Plant target = neighbors[index];
                neighbors.RemoveAt(index);

                if (target == null || target.UI == null) continue;

                MainPlaying.Instance.EnqueueWaterPlant(target, WaterSource.Mushroom, this);
            }
        }

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}
