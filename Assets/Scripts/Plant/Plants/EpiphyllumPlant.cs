using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EpiphyllumPlant : Plant
{
    public EpiphyllumPlant() : base(name: "昙花", PlantType.Epiphyllum, growthTime: 3, coin: 3, price: 12, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin}金币，场上随机一个非昙花的植物立即成熟。";

    public override void Maturing()
    {
        base.Maturing();

        var mp = MainPlaying.Instance;
        List<Plant> candidatePlants = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                //存在植物、还活着、并且不是昙花
                if (p != null && p.UI != null && p.type != PlantType.Epiphyllum)
                {
                    candidatePlants.Add(p);
                }
            }
        }

        if (candidatePlants.Count > 0)
        {
            int randomIndex = Random.Range(0, candidatePlants.Count);
            Plant pick = candidatePlants[randomIndex];

            //报告：记成「昙花直接催熟了这株」
            GameStats.TrackForcedMaturity(this, pick, pick.Maturing);
        }
    }
}