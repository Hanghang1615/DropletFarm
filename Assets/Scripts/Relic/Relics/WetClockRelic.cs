using UnityEngine;

/// <summary>
/// 湿润时钟：蓝色品质，价格30，唯一<br/>
/// <b>每 3 天额外获得 10 滴水</b>（买下后的第二天首次触发，之后每隔 3 天一次）<br/>
/// <br/>
/// 细节：<br/>
/// - 买下时记下当前 <see cref="MainPlaying.dayCount"/>，触发日 = 购买日 +1、+4、+7…<br/>
/// - 在 <see cref="AfterOneDayStartEventArgs"/> 发钱（同小水滴 / 人工降雨时机），
///   日终才扣租，所以当天加的水安全。<br/>
/// - 中途卖掉再买回：节奏从新的购买日重新起算。<br/>
/// - 走 `SummonWaterNumber` → 自动累计 `totalWaterGained`（飘字 + 对局统计）。
/// </summary>
public class WetClockRelic : Relic
{
    /// <summary>触发间隔（天）</summary>
    private const int IntervalDays = 3;

    /// <summary>每次触发获得的水量</summary>
    private const int WaterGain = 10;

    /// <summary>买下当天记录的 dayCount（-1 = 未激活）</summary>
    private int buyDay = -1;

    public WetClockRelic() : base(RelicType.WetClock, "湿润时钟", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每{IntervalDays}天额外获得{WaterGain}滴水（买下第二天首次触发）";

    public override void Activate()
    {
        buyDay = MainPlaying.Instance.dayCount;
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        buyDay = -1;
    }

    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || buyDay < 0) return;

        //购买后的第二天算第 1 天：购买日 +1、+4、+7… 触发
        int elapsed = mp.dayCount - buyDay;
        if (elapsed < 1 || (elapsed - 1) % IntervalDays != 0) return;

        mp.waterCount += WaterGain;
        SummonWaterNumber(WaterGain);   //格子左侧飘水 + 累计统计
        mp.UpdateUIs();
    }
}
