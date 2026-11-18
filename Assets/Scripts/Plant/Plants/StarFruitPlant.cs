using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 星星果：果类，蓝色品质，售价15，成长值4，金币值6<br/>
/// 成熟时，场上每有一种不同的果类植物（按品种算，含自己），额外获得 1 金币
/// </summary>
public class StarFruitPlant : Plant
{
    /// <summary>场上每有一种果类，成熟时额外获得的金币</summary>
    private const int CoinPerType = 1;

    public StarFruitPlant() : base(name: "星星果", PlantType.StarFruit, growthTime: 4, coin: 6, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，场上每有一种果类就额外获得{CoinPerType}金币（当前额外+{CountFruitTypes() * CoinPerType}金币）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        //base 会：MatureCount++、发钱、清空水与临时加成、发布成熟事件
        base.Maturing();

        //成熟事件里的订阅者可能已经把星星果弄没了
        if (UI == null) return;

        int extra = CountFruitTypes() * CoinPerType;
        if (extra <= 0) return;

        GainCoin(extra);
        UI.SummonCoinNumber(extra);
        UI?.UpdateInfos();
    }

    /// <summary>
    /// 场上果类植物的品种数（含自己）<br/>
    /// 描述文本里要用到，所以必须容忍「还没进游戏 / 场地未初始化」
    /// </summary>
    private static int CountFruitTypes()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return 0;

        HashSet<PlantType> types = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (!IsFruit(p)) continue;

                types.Add(p.type);
            }
        }

        return types.Count;
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
