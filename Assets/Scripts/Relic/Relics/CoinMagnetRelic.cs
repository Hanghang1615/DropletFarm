using UnityEngine;

/// <summary>
/// 吸金磁：绿色品质，价格15<br/>
/// <b>蘑菇类植物每成熟 3 次获得 5 金币</b><br/>
/// <br/>
/// 细节：<br/>
/// - **全场累计**：所有蘑菇的成熟次数合起来算，凑满 3 次就发一次（余数留到下一次）。<br/>
/// - 「花草菇果」带蘑菇标签，也算蘑菇。<br/>
/// - 金币走 <see cref="Relic.SummonCoinNumber"/> → 自动累计到 `totalCoinGained`，描述末尾会显示「（已累计+X¥）」。<br/>
/// - 成熟常发生在浇水连锁中途（plants 数据未稳定），所以只调 `RefreshCoinUI()`，不能调完整 `UpdateUIs()`。
/// </summary>
public class CoinMagnetRelic : Relic
{
    /// <summary>每累计多少次蘑菇成熟，发一次金币</summary>
    private const int MaturesPerTrigger = 3;

    /// <summary>每次达标发放的金币数</summary>
    private const int CoinPerTrigger = 5;

    /// <summary>全场累计的蘑菇成熟次数（余数保留到下一次）</summary>
    private int matureCounter;

    public CoinMagnetRelic() : base(RelicType.CoinMagnet, "吸金磁", 15, Rarity.Green)
    {

    }

    public override string Description =>
        $"蘑菇类植物每成熟{MaturesPerTrigger}次获得{CoinPerTrigger}金币。";

    public override void Activate()
    {
        matureCounter = 0;

        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);

        matureCounter = 0;
    }

    /// <summary>
    /// 累计蘑菇成熟次数，每满 MaturesPerTrigger 次发一次金币
    /// </summary>
    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        if (e.plant == null) return;
        if (!e.plant.IsMushroom) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        matureCounter++;

        //还没满：什么都不做（余数留到下一次）
        if (matureCounter < MaturesPerTrigger) return;

        //用 -= 而不是 =0：以后调成「每4次」也不会吃掉多出来的进度
        matureCounter -= MaturesPerTrigger;

        mp.coin += CoinPerTrigger;
        SummonCoinNumber(CoinPerTrigger);   //格子左侧飘金币，同时累计 totalCoinGained

        //成熟常在浇水连锁中途，只刷金币文本
        mp.RefreshCoinUI();
    }
}
