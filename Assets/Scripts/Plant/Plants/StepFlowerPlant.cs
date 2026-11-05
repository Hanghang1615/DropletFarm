using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StepFlowerPlant : Plant
{
    public StepFlowerPlant() : base(name: "节节花", PlantType.StepFlower, growthTime: 1, coin: 1, price: 5)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin}金币，并增加1成长值和2获取金币数。";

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

        //成长值与金币值永久各加一份（Add 内部会刷 UI，并按新成长值检查「水够就成熟」）
        buffs.Add(BuffType.StepFlowerGain, this, 1);

        ClearPerMatureBonuses();

        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}