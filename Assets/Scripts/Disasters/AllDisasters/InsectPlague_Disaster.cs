using System.Collections.Generic;
using UnityEngine;

public class InsectPlague_Disaster : DisasterBase
{
    public override string DisasterName => "虫灾";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天一半植物生长值+1，第二天重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    private Dictionary<Plant, int> _recordPlants = new Dictionary<Plant, int>();
    private bool _isWaitingFinalRestore;

    public override void Activate()
    {
        base.Activate();
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        // 统一：先恢复上一轮被虫灾影响的植物
        RecoverPlants();
        _recordPlants.Clear();

        // 如果是等待最后一次恢复，恢复完直接结束灾难
        if (_isWaitingFinalRestore)
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        // 收集场上所有存活植物（包含杂草）
        List<Plant> candidates = new List<Plant>();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null)
                {
                    candidates.Add(p);
                }
            }
        }

        // 取一半，向下取整
        int pickCount = candidates.Count / 2;
        for (int i = 0; i < pickCount; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Plant target = candidates[idx];
            candidates.RemoveAt(idx);

            // 记录加成前的值
            _recordPlants[target] = target.growthTime;
            target.growthTime += 1;
            target.UI?.UpdateInfos();
        }

        mp.UpdateUIs();

        RemainDays--;
        // 倒计时归零，标记：下一轮开局只做恢复、不再选新植物，然后结束灾难
        if (RemainDays <= 0)
        {
            _isWaitingFinalRestore = true;
        }
    }

    private void RecoverPlants()
    {
        List<Plant> toRemoveKey = new List<Plant>();
        foreach (var kvp in _recordPlants)
        {
            Plant p = kvp.Key;
            int originalGrow = kvp.Value;

            // 植物可能这一天里已经死了（销毁时 UI 会被置空），不能再改数据/刷 UI
            if (p == null || p.UI == null)
            {
                toRemoveKey.Add(p);
                continue;
            }

            //虫灾是给 GrowValue +1；恢复反向减去1
            //走 ReduceGrowthTime：保证成长值至少为1，且降低后水量够了会立即成熟一次
            p.ReduceGrowthTime(1);
            if (p.UI != null) p.UI.UpdateInfos();
            toRemoveKey.Add(p);
        }
        foreach (var p in toRemoveKey)
        {
            _recordPlants.Remove(p);
        }
    }

    public override void End()
    {
        base.End();
    }
}
