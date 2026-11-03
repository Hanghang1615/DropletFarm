using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClusterShroomPlant : Plant
{
    public ClusterShroomPlant() : base(name: "丛菇", PlantType.ClusterShroom, growthTime: 3, coin: 2, price: 4)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{Coin}金币。受到玩家浇水时，场上其他所有丛菇生长一次。";

    public override bool WaterOnce(bool isPlayerWater, object source = null)
    {
        bool grew = base.WaterOnce(isPlayerWater, source);
        if (!isPlayerWater)
            return grew;

        var mp = MainPlaying.Instance;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null && p.type == PlantType.ClusterShroom && p != this)
                {
                    mp.EnqueueWaterPlant(p, false, this);
                }
            }
        }

        return grew;
    }
}