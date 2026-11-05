using UnityEngine;

/// <summary>
/// 涨价：灾难期间商店所有价格增加25%
/// </summary>
public class PriceIncrease_Disaster : DisasterBase
{
    /// <summary>
    /// 价格上涨的比例
    /// </summary>
    private const float PriceUpPercent = 25f;

    public override DisasterType type => DisasterType.PriceIncrease;

    public override string DisasterName => "涨价";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：商店所有价格增加{PriceUpPercent:F0}%。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        //只改倍率，所有商店售价都由 MainPlaying.Shop.GetShopPrice 换算
        mp.Shop.shopPriceMultiplier = 1f + PriceUpPercent / 100f;

        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        base.Activate();   //内部已调 UpdateUIs，价格显示会跟着刷新
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾（End 里恢复价格倍率）
        if (!TickDay()) return;

        mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        End();
    }

    public override void End()
    {
        mp.Shop.shopPriceMultiplier = 1f;

        base.End();        //内部已调 UpdateUIs
    }
}
