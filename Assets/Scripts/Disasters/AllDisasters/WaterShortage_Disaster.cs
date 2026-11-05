using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaterShortage_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.WaterShortage;

    public override string DisasterName => "缺水";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天开始时失去2滴水。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        base.Activate();
        // 订阅一天开始前事件
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾，不再扣水
        if (TickDay())
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        mp.waterCount -= 2;
        if (mp.waterCount < 0)
        {
            mp.waterCount = 0;
        }

        mp.UpdateUIs();
    }

    public override void End()
    {
        base.End();
    }
}
