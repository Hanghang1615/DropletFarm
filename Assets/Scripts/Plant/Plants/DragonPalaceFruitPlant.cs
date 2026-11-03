using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 龙宫果：果类，金色品质，价格40，成长值4，金币值4<br/>
/// 场上所有果类植物（含自己）成长值 -1，最低为 1；离开/死亡时还原。<br/>
/// 每天开始时，场上所有植物各生长 2 次。
/// </summary>
public class DragonPalaceFruitPlant : Plant
{
    /// <summary>
    /// 对场上果类植物减少的成长值
    /// </summary>
    private const int GrowthReduce = 1;

    /// <summary>
    /// 每天开始时每株植物生长的次数
    /// </summary>
    private const int DailyGrowTimes = 1;

    private StatAura aura;

    public DragonPalaceFruitPlant() : base(name: "龙宫果", PlantType.DragonPalaceFruit, growthTime: 4, coin: 4, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{Coin}金币。种下后，场上所有果类植物成长值-{GrowthReduce}（最低为1）。每天开始时，场上所有植物各生长{DailyGrowTimes}次。";

    public override void Summon()
    {
        //防止重复绑定
        aura?.Dispose();

        //全场所有果类（包含自己）成长值 -1
        aura = new StatAura(this, -GrowthReduce, 0, IsFruit, StatAura.CollectAllPlants, includeOwner: true);
        aura.Subscribe();

        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);

        //先把成长值还原回去，再走销毁流程
        aura?.Dispose();
        aura = null;

        base.Destroy();
    }

    /// <summary>
    /// 每天开始：场上所有植物各生长 2 次（含自己，任何类型）
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁引发成熟/死亡/变形，直接遍历网格不安全
        List<Plant> targets = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                targets.Add(p);
            }
        }

        foreach (Plant p in targets)
        {
            for (int i = 0; i < DailyGrowTimes; i++)
            {
                //前面的生长可能已经把它（甚至自己）弄死了
                if (p == null || p.UI == null) break;

                //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
                p.WaterOnce(false, this);
            }
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
