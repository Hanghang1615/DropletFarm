using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 催枝果：果类，绿色品质，售价8，成长值3，金币值3<br/>
/// 成熟时，场上随机一株其他果类植物生长 2~3 次（不会催到别的催枝果）
/// </summary>
public class CatalystFruitPlant : Plant
{
    /// <summary>被催生的植物最少生长几次</summary>
    private const int MinGrowTimes = 2;

    /// <summary>被催生的植物最多生长几次</summary>
    private const int MaxGrowTimes = 3;

    public CatalystFruitPlant() : base(name: "催枝果", PlantType.CatalystFruit, growthTime: 3, coin: 3, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币，场上随机1株其他果类植物生长{MinGrowTimes}~{MaxGrowTimes}次（催枝果除外）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        //base 会：MatureCount++、发钱、清空水与临时加成、发布成熟事件
        base.Maturing();

        //成熟事件里的订阅者可能已经把催枝果弄没了
        if (UI == null) return;

        var mp = MainPlaying.Instance;

        //先收集候选：被选中的植物生长时可能连锁死亡/变形，直接遍历网格不安全
        List<Plant> candidates = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p == this) continue;
                if (!IsFruit(p)) continue;

                //不会催到别的催枝果，避免互相催生
                if (p.type == PlantType.CatalystFruit) continue;

                candidates.Add(p);
            }
        }

        //场上没有别的果类可催
        if (candidates.Count == 0) return;

        //随机挑一株
        Plant target = candidates[Random.Range(0, candidates.Count)];

        //生长 2~3 次（Random.Range 的 int 版本上界不含，所以 +1）
        int growTimes = Random.Range(MinGrowTimes, MaxGrowTimes + 1);

        for (int i = 0; i < growTimes; i++)
        {
            //前面的生长可能已经把目标弄死了（摧毁时 UI 会被置空）
            if (target == null || target.UI == null) break;

            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            target.WaterOnce(WaterSource.None, this);
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
