using UnityEngine;

/// <summary>
/// 成长基金：蓝色品质，价格35<br/>
/// 全场每累计 <b>2 次</b>「<b>蘑菇浇水</b>造成的生长」→ 获得1金币<br/>
/// <br/>
/// ⚠ 玩家手动浇水 <b>不算</b>（不是蘑菇浇的）。
/// </summary>
public class GrowthFundRelic : Relic
{
    /// <summary>
    /// 每累计多少次蘑菇浇水的生长，发一次金币
    /// </summary>
    private const int GrowthsPerCoin = 2;

    /// <summary>
    /// 每次达标发放的金币数
    /// </summary>
    private const int CoinPerTrigger = 1;

    /// <summary>
    /// 全场累计的「蘑菇浇水的生长」次数（跨植物累加，余数会留到下一次）<br/>
    /// 只在本次遗物生效期间累计；卖出后重新买回会从 0 开始
    /// </summary>
    private int growthCounter;

    public GrowthFundRelic() : base(RelicType.GrowthFund, "成长基金", 35, Rarity.Blue)
    {

    }

    public override string Description => $"全场每累计{GrowthsPerCoin}次植物生长（蘑菇浇水），获得{CoinPerTrigger}金币。";

    public override void Activate()
    {
        growthCounter = 0;

        MainPlaying.Instance.eventAggregator.Subscribe<PlantGrewEventArgs>(OnPlantGrew);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantGrewEventArgs>(OnPlantGrew);

        growthCounter = 0;
    }

    /// <summary>
    /// 累计蘑菇浇水的生长次数，每满 GrowthsPerCoin 次发一次金币
    /// </summary>
    private void OnPlantGrew(PlantGrewEventArgs e)
    {
        //只要蘑菇浇水；玩家浇水 / 纯系统来源都不算
        if (!e.water.isMushroomWater) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        growthCounter++;

        //还没满：什么都不做（余数留到下一次）
        if (growthCounter < GrowthsPerCoin) return;

        //满额就扣掉，用 -= 而不是 =0：万一以后调成「每3次」，一次触发也不会吃掉多出来的进度
        growthCounter -= GrowthsPerCoin;

        mp.coin += CoinPerTrigger;
        SummonCoinNumber(CoinPerTrigger);   //格子左侧飘金币

        //生长可能发生在一次浇水的连锁里（plants 数据未稳定），只刷金币文本
        mp.RefreshCoinUI();
    }
}
