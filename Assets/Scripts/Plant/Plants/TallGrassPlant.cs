using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TallGrassPlant : Plant
{
    public TallGrassPlant() : base(name: "高草丛", PlantType.TallGrass, growthTime: 3, coin: 4, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，额外获得等同于场上草类植物总数的金币（含自己，当前额外+{CountFieldGrass()}金币）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        int grassCount = CountFieldGrass();

        int totalGain = coin + grassCount;
        GainCoin(totalGain);
        UI.SummonCoinNumber(totalGain);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }

    /// <summary>
    /// 场上草类植物的株数（含自己）<br/>
    /// 描述文本里要用到，所以必须容忍「还没进游戏 / 场地未初始化」
    /// </summary>
    private static int CountFieldGrass()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return 0;

        int grassCount = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.SpecialNames == null) continue;
                if (!p.SpecialNames.Contains(SpecialName.Grass)) continue;

                grassCount++;
            }
        }

        return grassCount;
    }
}
