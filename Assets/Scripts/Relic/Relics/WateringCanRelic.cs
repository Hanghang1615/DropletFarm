using UnityEngine;

/// <summary>
/// 洒水壶：绿色品质，价格15，<b>非唯一</b>（可以同时拥有多个，各算各的）<br/>
/// <b>此遗物被回收时获得 6 滴水</b>（回收<b>不返还金币</b>）<br/>
/// <br/>
/// 实现说明：<br/>
/// - 回收只给水的部分靠覆写 <see cref="Relic.SellPrice"/> 返回 0 +
///   <see cref="Relic.SellRewardText"/> 显示「6水」，这样 Tooltip / 回收确认面板 / 卖掉提示三处文案都正确。<br/>
/// - 真正加水放在 <see cref="Deactivate"/>：`MainPlaying.SellRelic` 里是
///   「先 `Deactivate()`（此时 `UI` 仍然有效），再清格子」，所以这里既能加水也能飘字。<br/>
/// - 走 `SummonWaterNumber` → 自动累计 `totalWaterGained`。
/// </summary>
public class WateringCanRelic : Relic
{
    /// <summary>回收时获得的水滴数</summary>
    private const int WaterGain = 6;

    public WateringCanRelic() : base(RelicType.WateringCan, "洒水壶", 15, Rarity.Green)
    {

    }

    public override string Description => $"此遗物被回收时获得{WaterGain}滴水。";

    /// <summary>回收不返还金币，只给水</summary>
    public override int SellPrice => 0;

    /// <summary>回收面板/提示里显示「6水」而不是「0¥」</summary>
    public override string SellRewardText => $"{WaterGain}水";

    /// <summary>
    /// 本遗物的收益就是「被回收」，描述里已写明给 6 水，
    /// 商店 / 遗物栏的 Tooltip 不再额外标一行回收价（用户要求）
    /// </summary>
    public override bool ShowSellPriceInTooltip => false;

    public override void Activate()
    {
        //平时没有任何效果：只在被回收时触发（见 Deactivate）
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        mp.waterCount += WaterGain;

        SummonWaterNumber(WaterGain);   //此刻 UI 仍有效，能飘字并累计 totalWaterGained
        mp.RefreshWaterUI();            //回收流程里只刷水文本更安全
    }
}
