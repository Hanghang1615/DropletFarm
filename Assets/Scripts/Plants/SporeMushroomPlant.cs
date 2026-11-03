using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SporeMushroomPlant : Plant
{
    public SporeMushroomPlant() : base(name: "孢子", PlantType.SporeMushroom, growthTime: 4, coin: 0, price: 1, rarity: Rarity.White)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时死亡。";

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

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        //成熟后直接移除自己
        MainPlaying.Instance.RemovePlant(this);
    }
}
