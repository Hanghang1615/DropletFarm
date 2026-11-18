using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MagicMushroomPlant: Plant
{
    public MagicMushroomPlant() : base(name: "魔力菇", PlantType.MagicMushroom, growthTime: 3, coin: 3, price: 15,rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币。自身生长时，场上随机1株非魔力菇植物也生长1次。";

    public override bool WaterOnce(WaterSource waterFrom = default, object source = null)
    {
        bool grew = base.WaterOnce(waterFrom, source);

        //自身都没长（到30次上限 / 被遗物否决），就不应该再让别人长
        if (!grew) return false;

        List<Plant> allAlivePlants = new();
        var mp = MainPlaying.Instance;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null && p.UI != null && p.type != PlantType.MagicMushroom)
                {
                    allAlivePlants.Add(p);
                }
            }
        }

        if (allAlivePlants.Count > 0)
        {
            int idx = Random.Range(0, allAlivePlants.Count);
            Plant target = allAlivePlants[idx];
            mp.EnqueueWaterPlant(target, WaterSource.Mushroom, this);
        }

        return true;
    }
}