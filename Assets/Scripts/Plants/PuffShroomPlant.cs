using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class PuffShroomPlant : Plant
{
    public PuffShroomPlant() : base(name: "小喷菇", PlantType.PuffShroom, growthTime: 2, coin: 2, price: 4)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }
    public override string Description => $"成熟时获得{Coin}金币，上下左右4格植物中的随机1个植物生长1次。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;
        GainCoin(Coin);
        UI.SummonCoinNumber(Coin);
        water = 0;
        tempCoinBonus = 0;
        UI.UpdateInfos();

        List<Plant> neighbors = Get4Neighbors();
        if (neighbors.Count > 0)
        {
            int randIndex = Random.Range(0, neighbors.Count);
            Plant target = neighbors[randIndex];
            MainPlaying.Instance.EnqueueWaterPlant(target, false, this);
        }

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}
