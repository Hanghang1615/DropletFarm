using System.Collections.Generic;
using UnityEngine;

public class Monsoon_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Monsoon;

    public override string DisasterName => "季风";
    public override string Description => "立即交换场上部分植物的位置";
    public override bool IsInstant => true;

    public override int RemainDays { get; set; } = 0;

    public override void Activate()
    {
        base.Activate();
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        mp.eventAggregator.Subscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        List<(int x, int y, Plant plant)> allPlants = new List<(int, int, Plant)>();
        List<(int x, int y)> emptySlots = new List<(int x, int y)>();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null)
                {
                    allPlants.Add((x, y, p));
                }
                else
                {
                    emptySlots.Add((x, y));
                }
            }
        }

        int totalPlantCount = allPlants.Count;
        int pickCount;

        if (totalPlantCount < 2)
        {
            // 0、1株，不触发效果
            mp.UpdateUIs();
            return;
        }
        else if (totalPlantCount >= 2 && totalPlantCount <= 7)
        {
            pickCount = 2;
        }
        else if (totalPlantCount >= 8 && totalPlantCount <= 11)
        {
            pickCount = 3;
        }
        else
        {
            pickCount = 4;
        }

        // 随机选出 pickCount 株植物
        List<(int x, int y, Plant plant)> selectedPlants = new List<(int, int, Plant)>();
        for (int i = 0; i < pickCount; i++)
        {
            int r = Random.Range(0, allPlants.Count);
            selectedPlants.Add(allPlants[r]);
            allPlants.RemoveAt(r);
        }

        // 收集所有可用目标位置：选中植物原位置 + 全部空地
        List<(int x, int y)> targetPositions = new();
        foreach (var item in selectedPlants)
        {
            targetPositions.Add((item.x, item.y));
        }
        foreach (var slot in emptySlots)
        {
            targetPositions.Add(slot);
        }

        // 打乱位置列表
        Shuffle(targetPositions);

        // 把选中植物依次挪到打乱后的位置里
        // 注意：必须走 MovePlants（会同步 plants 网格、cellGameObjects、植物自身坐标与格子UI）
        // 否则网格数据与UI会错位——点A浇水却让B生长
        List<(Plant plant, int x, int y)> moves = new List<(Plant, int, int)>();
        for (int i = 0; i < selectedPlants.Count; i++)
        {
            var plantItem = selectedPlants[i];
            var destPos = targetPositions[i];

            moves.Add((plantItem.plant, destPos.x, destPos.y));
        }

        mp.MovePlants(moves);

        mp.UpdateUIs();
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void OnAfterDayEnd(AfterOneDayEndEventArgs args)
    {
        mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        mp.eventAggregator.Unsubscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
        End();
    }

    public override void End()
    {
        base.End();
    }
}
