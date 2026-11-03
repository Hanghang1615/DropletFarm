using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蛋黄果：果类，金色品质，售价35，成长值3，金币值1<br/>
/// 场上其他果类植物每成熟 2 次，自身获取金币数 +1（其他蛋黄果成熟也算），第二天重置
/// </summary>
public class EggYolkFruitPlant : Plant
{
    /// <summary>
    /// 其他果类每成熟这么多次，给自己加一次金币值
    /// </summary>
    private const int MaturesPerBonus = 2;

    /// <summary>
    /// 每次触发时给自己加的金币值
    /// </summary>
    private const int CoinBonus = 1;

    /// <summary>
    /// 当天已经累计的其他果类成熟次数（不足 MaturesPerBonus 的余数，第二天清零）
    /// </summary>
    private int matureCounter;

    public EggYolkFruitPlant() : base(name: "蛋黄果", PlantType.EggYolkFruit, growthTime: 3, coin: 1, price: 35, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{Coin}金币。场上其他果类每成熟{MaturesPerBonus}次，自身获取金币数+{CoinBonus}，第二天重置。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnFruitMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Destroy()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnFruitMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        base.Destroy();
    }

    /// <summary>
    /// 其他果类成熟：累计次数，凑够 MaturesPerBonus 次就 +1 金币值
    /// </summary>
    private void OnFruitMaturing(PlantMaturingEventArgs e)
    {
        //连锁里可能已经被铲掉了
        if (UI == null) return;

        Plant matured = e.plant;
        if (matured == null || matured == this) return;
        if (!IsFruit(matured)) return;

        matureCounter++;
        if (matureCounter < MaturesPerBonus) return;

        //减去而不是直接清零：以后若改小/改大 MaturesPerBonus，余数也不会丢
        matureCounter -= MaturesPerBonus;

        //用 dailyCoinBonus：成熟时不会被清零，只在第二天开始时重置（tempCoinBonus 会被成熟清掉，不适用）
        dailyCoinBonus += CoinBonus;
        UI.UpdateInfos();
    }

    /// <summary>
    /// 新的一天开始：把当天累积的加成和计数进度都清掉
    /// </summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs e)
    {
        if (UI == null) return;

        matureCounter = 0;

        if (dailyCoinBonus == 0) return;

        dailyCoinBonus = 0;
        UI.UpdateInfos();
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
