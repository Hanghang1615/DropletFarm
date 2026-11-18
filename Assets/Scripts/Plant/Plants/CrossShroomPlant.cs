using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 十字菇：蘑菇类，绿色品质，价格8，成长值3，金币值3<br/>
/// 成熟时，选取自身所在的一行或一列，该行/列上的其它植物各生长1次<br/>
/// 选择规则：同一排没有植物就一定浇一列，同一列没有植物就一定浇一排；
/// 都有或都没有时才真正随机（50/50）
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

        //先数一排、一列各有几株别的植物（决定是强制还是随机）
        int rowCount = 0, colCount = 0;
        for (int i = 0; i < mp.size; i++)
        {
            if (i != x && mp.plants[y][i] != null) rowCount++;
            if (i != y && mp.plants[i][x] != null) colCount++;
        }

        //选择规则：
        //- 一排没植物、一列有 → 必走列
        //- 一列没植物、一排有 → 必走行
        //- 都有 或 都没有 → 真随机
        bool pickRow;
        if (rowCount == 0 && colCount > 0) pickRow = false;
        else if (colCount == 0 && rowCount > 0) pickRow = true;
        else pickRow = Random.value < 0.5f;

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
