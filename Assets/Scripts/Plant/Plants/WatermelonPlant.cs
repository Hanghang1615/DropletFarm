using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WatermelonPlant : Plant
{
    public WatermelonPlant() : base(name: "西瓜", PlantType.Watermelon, growthTime: 3, coin: 2, price: 12, rarity: Rarity.Blue)
    {

    }

    public override string Description =>
        $"成熟时获得{coin}金币，额外获得等同于当前剩余水滴数量的金币（当前额外+{GetExtraCoin()}金币）。";

    /// <summary>
    /// 成熟时额外获得的金币数 = 当前剩余水滴数量（保底 0）<br/>
    /// 描述文本和发钱都用这个，保证两边永远一致
    /// </summary>
    private static int GetExtraCoin()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return 0;

        return Mathf.Max(mp.waterCount, 0);
    }

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        int extCoin = GetExtraCoin();
        GainCoin(coin + extCoin);
        UI.SummonCoinNumber(coin + extCoin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}