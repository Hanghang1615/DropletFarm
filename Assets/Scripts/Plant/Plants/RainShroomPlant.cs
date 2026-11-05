using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 雨菇：蘑菇类，金色品质，价格40，成长值3，金币值4<br/>
/// 成熟时，场上所有非雨菇植物各生长1次
/// </summary>
public class RainShroomPlant : Plant
{
    public RainShroomPlant() : base(name: "雨菇", PlantType.RainShroom, growthTime: 3, coin: 4, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币。场上所有非雨菇植物各生长1次。";

    public override void Maturing()
    {
        base.Maturing();

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁成熟/死亡，直接边遍历网格边改动不安全
        List<Plant> targets = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null) continue;

                //非雨菇（自己也属于雨菇，天然被排除）
                if (p.type == PlantType.RainShroom) continue;

                targets.Add(p);
            }
        }

        foreach (Plant p in targets)
        {
            if (p == null || p.UI == null) continue;

            //不算玩家浇水，统一走浇水队列
            mp.EnqueueWaterPlant(p, WaterSource.Mushroom, this);
        }
    }
}
