using System.Collections.Generic;
using UnityEngine;

public class Wither_Disaster : DisasterBase
{
    public override string DisasterName => "萎靡";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天两个非白色植物金币产出归0，第二天重置。";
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
        // 统一：先恢复上一轮被萎靡的植物
        RecoverPlants();
        _recordPlants.Clear();

        // 如果是等待最后一次恢复，恢复完直接结束灾难
        if (_isWaitingFinalRestore)
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        // 收集候选植物：存活、非白色品质（玉米/杂草/孢子不选）
        List<Plant> candidates = new List<Plant>();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null && p.rarity != Rarity.White)
                {
                    candidates.Add(p);
                }
            }
        }

        int pickCount = Mathf.Min(2, candidates.Count);
        for (int i = 0; i < pickCount; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Plant target = candidates[idx];
            candidates.RemoveAt(idx);

            //清零 = 减掉当前全部金币。走 ReduceCoin：金币不会被扣成负数，
            //返回的实际扣减量记下来，结束时原样加回（中途被别的效果改过也不会加多）
            _recordPlants[target] = target.ReduceCoin(target.coin);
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
            int originalCoin = kvp.Value;

            // 植物可能这一天里已经死了（销毁时 UI 会被置空）
            // 用 UI == null 判断存活：Plant 是普通 C# 类，已死对象不等于 null，
            // 直接 p.UI.UpdateInfos() 会抛空引用，进而中断整个日结流程
            if (p == null || p.UI == null)
            {
                toRemoveKey.Add(p);
                continue;
            }

            // 萎靡等价于 p.coin -= originalCoin（originalCoin 是当时**实际**扣掉的量）；
            // 恢复反向补偿，统一 +=
            p.coin += originalCoin;
            p.UI.UpdateInfos();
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
