using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小蜜蜂：绿色品质，价格15，唯一<br/>
/// <b>每天开始时，场上每有一株花类植物，获得 2 金币</b><br/>
/// <br/>
/// - 直接给钱包发钱，走 <see cref="Relic.SummonCoinNumber"/> → 自动累计到 `totalCoinGained`，
///   描述末尾会自动显示「（已累计+X¥）」。<br/>
/// - 「花草菇果」带花标签，也算花类；持有「花之痴迷」时全场都算花类。<br/>
/// - 挂在 `AfterOneDayStart`（此时水已补满、MatureCount 已重置），与其他「每天开始」遗物一致。
/// </summary>
public class LittleBeeRelic : Relic
{
    /// <summary>
    /// 每株花类植物提供的金币
    /// </summary>
    private const int CoinPerFlower = 2;

    public LittleBeeRelic() : base(RelicType.LittleBee, "小蜜蜂", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"每天开始时，场上每有一株花类植物获得{CoinPerFlower}金币。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //数花类数量（不需要快照，因为这里只数不动作）
        int count = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.SpecialNames == null) continue;

                if (p.SpecialNames.Contains(SpecialName.Flower)) count++;
            }
        }

        if (count <= 0) return;

        int gain = count * CoinPerFlower;

        mp.coin += gain;
        SummonCoinNumber(gain);   //格子左侧飘金币，同时累计 totalCoinGained

        mp.RefreshCoinUI();
    }
}
