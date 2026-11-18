using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 缺货：灾难期间商店最后一个植物格子（第 4 格，最右）一直显示「已售出」<br/>
/// <br/>
/// 实现：<see cref="MainPlaying.shopLastSlotSoldOut"/> 标记 + 商品格自己的 <c>productIndex</c>。<br/>
/// - **不写进商品的 `isSold`**：那个字段代表「真的被买走了」，混用会导致灾难结束后仍无法购买。<br/>
/// - 结束（或灾难被清掉）时清标记并刷新商店 UI，格子立刻恢复可买。<br/>
/// - 天数在 <see cref="OnBeforeDayEnd"/> 递减。
/// </summary>
public class OutOfStock_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.OutOfStock;

    public override string DisasterName => "缺货";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：商店最后1个植物格子一直处于已售出状态。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>本灾难是否已经把标记打开了（防止 End 被调用两次时乱改）</summary>
    private bool applied;

    public override void Activate()
    {
        base.Activate();

        var mpp = MainPlaying.Instance;
        mpp.Shop.shopLastSlotSoldOut = true;
        applied = true;

        //立刻让商店显示出「已售出」
        mpp.Shop.UpdateShopUI();

        mpp.eventAggregator.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    public override void End()
    {
        var mpp = MainPlaying.Instance;

        mpp.eventAggregator.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);

        //清标记 + 刷商店：格子恢复可买
        if (applied)
        {
            applied = false;
            mpp.Shop.shopLastSlotSoldOut = false;
        }

        //base.End 里的 UpdateUIs 会走 UpdateShopUI，从而刷新商品格
        base.End();
    }

    /// <summary>一天结束：扣天数，减到 0 就结束灾难（格子恢复）</summary>
    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        RemainDays--;

        if (RemainDays <= 0)
        {
            End();
        }
    }
}
