using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StepFlowerPlant : Plant
{
    public StepFlowerPlant() : base(name: "节节花", PlantType.StepFlower, growthTime: 1, coin: 1, price: 5)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{Coin}金币，并增加1成长值和2获取金币数。";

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
        coin += 2;
        growthTime += 1;
        tempCoinBonus = 0;

        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}