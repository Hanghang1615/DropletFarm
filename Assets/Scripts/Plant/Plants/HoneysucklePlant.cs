using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 金银花：花类，金色品质，价格35，成长值3，金币值1<br/>
/// 成熟时，额外获得等同于场上所有花类植物金币值（整合后的 coin，含遗物/临时加成）总和的金币<br/>
/// 该总和包含自己（自己的 coin 会被算两次）
/// </summary>
public class HoneysucklePlant : Plant
{
    public HoneysucklePlant() : base(name: "金银花", PlantType.Honeysuckle, growthTime: 3, coin: 3, price: 35, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，并额外获得等同于场上所有花类植物金币值总和的金币（含自己，当前额外+{CountFlowerCoin()}金币）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        var mp = MainPlaying.Instance;

        int flowerCoinSum = CountFlowerCoin();
        int total = coin + flowerCoinSum;

        GainCoin(total);
        UI.SummonCoinNumber(total);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        mp.eventAggregator.Publish(ref e);
    }

    /// <summary>
    /// 场上所有花类植物「整合后的金币值」之和（coin，含遗物/临时/当日加成，含自己）<br/>
    /// 描述文本里要用到，所以必须容忍「还没进游戏 / 场地未初始化」
    /// </summary>
    private static int CountFlowerCoin()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return 0;

        int flowerCoinSum = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.SpecialNames == null) continue;
                if (!p.SpecialNames.Contains(SpecialName.Flower)) continue;

                flowerCoinSum += p.coin;
            }
        }

        return flowerCoinSum;
    }
}
