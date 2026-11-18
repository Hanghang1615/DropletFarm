using UnityEngine;

/// <summary>
/// 无限水：金色品质，价格50，唯一<br/>
/// 每天开始时失去5滴水，手动给植物浇水时有66%概率获得1滴水
/// </summary>
public class InfiniteWaterRelic : Relic
{
    /// <summary>
    /// 每天开始时失去的水滴数
    /// </summary>
    private const int DailyWaterCost = 5;

    /// <summary>
    /// 手动浇水时获得1滴水的概率
    /// </summary>
    private const float GainChance = 0.66f;

    public InfiniteWaterRelic() : base(RelicType.InfiniteWater, "无限水", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"每天开始时失去{DailyWaterCost}滴水，手动给植物浇水时有{GainChance * 100f:F0}%概率获得1滴水。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        MainPlaying.Instance.eventAggregator.Subscribe<PlayerWaterEventArgs>(OnPlayerWater);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlayerWaterEventArgs>(OnPlayerWater);
    }

    /// <summary>
    /// 每天开始时失去5滴水（不会低于0）
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        var mp = MainPlaying.Instance;
        mp.waterCount = Mathf.Max(0, mp.waterCount - DailyWaterCost);
        mp.UpdateUIs();
    }

    /// <summary>
    /// 手动浇水时 65% 概率返还1滴水<br/>
    /// 该事件在扣水之前发布，所以触发时相当于这次浇水不消耗水
    /// </summary>
    private void OnPlayerWater(PlayerWaterEventArgs e)
    {
        if (Random.value >= GainChance) return;

        var mp = MainPlaying.Instance;
        mp.waterCount += 1;
        SummonWaterNumber(1);   //格子中心飘 +1
        mp.UpdateUIs();
    }
}
