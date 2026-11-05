using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 牛奶果：果类，绿色品质，售价8，成长值5，金币值4<br/>
/// 每天开始时，场上每有一种不同的果类植物（按品种算，包含自己），自己就成熟一次
/// </summary>
public class MilkFruitPlant : Plant
{
    public MilkFruitPlant() : base(name: "牛奶果", PlantType.MilkFruit, growthTime: 5, coin: 4, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。每天开始时，场上每有一种不同的果类植物（含自己），自己就成熟一次。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        base.Destroy();
    }

    /// <summary>
    /// 每天开始：统计场上出现了多少「不同品种」的果类植物，然后让自己成熟同样次数
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        //连锁里可能已经被铲掉了
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //按 PlantType 去重：2个牛奶果 + 3个催枝果 + 1个糖心果 = 3 种
        HashSet<PlantType> fruitTypes = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (!IsFruit(p)) continue;

                fruitTypes.Add(p.type);
            }
        }

        int matureTimes = fruitTypes.Count;

        for (int i = 0; i < matureTimes; i++)
        {
            //成熟会触发其他植物（糖心果生长等），可能把自己弄没了
            if (UI == null) break;

            //一天最多成熟到今日本植物的上限，已经到上限就不再触发（与 WaterOnce 的判定保持一致）
            if (MatureCount >= MatureLimitPerDay) break;

            Maturing();
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
