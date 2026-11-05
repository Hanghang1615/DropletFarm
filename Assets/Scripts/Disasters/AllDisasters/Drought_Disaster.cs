using System.Collections.Generic;
using UnityEngine;

public class Drought_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Drought;

    public override string DisasterName => "干旱";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天开始时清空所有植物的剩余水量。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        base.Activate();
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾，不再清空一次水量
        if (TickDay())
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        // 遍历全场所有植物
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null)
                {
                    // 生长值归零，清空剩余水量
                    p.water = 0;
                    p.UI?.UpdateInfos();
                }
            }
        }

        mp.UpdateUIs();
    }

    public override void End()
    {
        base.End();
    }
}
