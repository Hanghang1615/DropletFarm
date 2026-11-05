using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FumeShroomPlant : Plant
{
    public FumeShroomPlant() : base(name: "大喷菇", PlantType.FumeShroom, growthTime: 3, coin: 4, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }
    public override string Description => $"成熟时获得{coin}金币，上下左右4格植物生长1次。";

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
            foreach(var target in neighbors)
            {
                MainPlaying.Instance.EnqueueWaterPlant(target, WaterSource.Mushroom, this);
            }
        }

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}
