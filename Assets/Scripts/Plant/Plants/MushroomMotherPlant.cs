using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MushroomMotherPlant : Plant
{
    public MushroomMotherPlant() : base(name: "蘑菇妈妈", PlantType.MushroomMother, growthTime: 5, coin: 4, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币，周围8格所有其他蘑菇类植物直接成熟（蘑菇妈妈除外）。";

    public override void Maturing()
    {
        base.Maturing();

        List<Plant> neighbors = Get8Neighbors();
        foreach (Plant p in neighbors)
        {
            //连锁中途可能已经有植物被 Destroy（UI 置空但还留在网格里）
            if (p == null || p.UI == null) continue;

            //属于蘑菇派系且不是蘑菇妈妈
            if (p.SpecialNames.Contains(SpecialName.Mushroom) && p.type != PlantType.MushroomMother)
            {
                //报告：记成「蘑菇妈妈直接催熟了这株」
                GameStats.TrackForcedMaturity(this, p, p.Maturing);
            }
        }
    }
}