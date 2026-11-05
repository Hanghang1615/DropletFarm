using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 十字菇：蘑菇类，绿色品质，价格8，成长值3，金币值3<br/>
/// 成熟时，随机选取自身所在的一行或一列，该行/列上的其它植物各生长1次
/// </summary>
public class CrossShroomPlant : Plant
{
    public CrossShroomPlant() : base(name: "十字菇", PlantType.CrossShroom, growthTime: 3, coin: 3, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币，并使自己所在的一行或一列（随机）上的其它植物各生长1次。";

    public override void Maturing()
    {
        base.Maturing();

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //随机选：横向那一行 或 纵向那一列
        bool pickRow = Random.value < 0.5f;

        //先快照：生长会连锁成熟/死亡，直接边遍历网格边改动不安全
        List<Plant> targets = new();

        if (pickRow)
        {
            for (int nx = 0; nx < mp.size; nx++)
            {
                if (nx == x) continue;   //不含自己
                Plant p = mp.plants[y][nx];
                if (p != null) targets.Add(p);
            }
        }
        else
        {
            for (int ny = 0; ny < mp.size; ny++)
            {
                if (ny == y) continue;   //不含自己
                Plant p = mp.plants[ny][x];
                if (p != null) targets.Add(p);
            }
        }

        foreach (Plant p in targets)
        {
            //前面的生长可能已经把它弄死了
            if (p == null || p.UI == null) continue;

            //不算玩家浇水，统一走浇水队列
            mp.EnqueueWaterPlant(p, WaterSource.Mushroom, this);
        }
    }
}
