using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UmbrellaMushroomPlant : Plant
{
    public UmbrellaMushroomPlant() : base(name: "伞菇", PlantType.UmbrellaMushroom, growthTime: 3, coin: 5, price: 35, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{Coin}金币。玩家浇水时自身不生长，使上下左右植物各生长一次。";

    public override bool WaterOnce(bool isPlayerWater, object source = null)
    {
        if (MatureCount > MatureLimitPerDay) return false;
        // 仅玩家手动浇水触发特殊效果
        if (isPlayerWater)
        {
            List<Plant> neighbors = Get4Neighbors();
            if (neighbors.Count > 0)
            {
                foreach (var p in neighbors)
                {
                    MainPlaying.Instance.EnqueueWaterPlant(p, false, this);
                }
            }

            //自己并没有生长
            return false;
        }

        // 非玩家浇水，正常生长
        return base.WaterOnce(isPlayerWater, source);
    }
}