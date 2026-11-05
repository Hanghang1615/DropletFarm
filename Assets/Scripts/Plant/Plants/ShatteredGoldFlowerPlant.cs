using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShatteredGoldFlowerPlant : Plant
{
    public ShatteredGoldFlowerPlant() : base(name: "碎金花", PlantType.ShatteredGoldFlower, growthTime: 1, coin: 1, price: 3)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin}金币，有60%概率额外获得1金币。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;
        //60%概率额外获得1金币
        int extCoin = 0;
        if (Random.value < 0.6f)
        {
            extCoin = 1;
        }
        GainCoin(coin + extCoin);
        UI.SummonCoinNumber(coin + extCoin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

    }
}
