using System.Collections.Generic;
using UnityEngine;

public class WeedOvergrow_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.WeedOvergrow;

    public override string DisasterName => "杂草丛生";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天开始时随机2个空地变成杂草。";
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
        //过完最后一天：今天只做收尾，不再长杂草
        if (TickDay())
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        // 收集所有空格子坐标
        List<(int x, int y)> emptyCells = new List<(int, int)>();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                if (mp.plants[y][x] == null)
                {
                    emptyCells.Add((x, y));
                }
            }
        }

        // 最多只放2株，空地不够就有多少放多少
        int spawnCount = Mathf.Min(2, emptyCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            int randomIndex = Random.Range(0, emptyCells.Count);
            var pos = emptyCells[randomIndex];
            emptyCells.RemoveAt(randomIndex);

            Plant weed = PlantFactory.Instance.GetPlant(PlantType.Weeds);
            mp.PlantAt(weed, pos.x, pos.y);
        }

        mp.UpdateUIs();
    }

    public override void End()
    {
        base.End();
    }
}
