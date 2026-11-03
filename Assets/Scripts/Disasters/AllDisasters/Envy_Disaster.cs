using System.Collections.Generic;
using UnityEngine;

public class Envy_Disaster : DisasterBase
{
    public override string DisasterName => "嫉妒";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：植物每天第一次成熟后生长值+1，第二天重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>
    /// 本轮已经被加过成长值的植物（每天开始时统一还原并清空）<br/>
    /// <br/>
    /// 以前用 _todayAffected/_yesterdayAffected 两天轮换，靠 AfterOneDayEnd 做快照，<br/>
    /// 但 <see cref="MainPlaying.OneDayEnd"/> 里 ProcessWaterQueue() 是在 AfterOneDayEnd **之后**才跑的，
    /// 那段时间里成熟的植物只进了 _todayAffected，而下一次还原只读 _yesterdayAffected → **成长值永久 +1 泄漏**。<br/>
    /// 改成单个集合、在还原时清空，就不会漏掉任何一次加成。
    /// </summary>
    private readonly HashSet<Plant> _affected = new HashSet<Plant>();

    private bool _isWaitingFinalRestore;

    public override void Activate()
    {
        base.Activate();
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        // 开局：先回滚上一轮的全部加成（并清空记录）
        RecoverPlants();

        if (_isWaitingFinalRestore)
        {
            MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
            MainPlaying.Instance.RemoveDisaster(this);
            End();
            return;
        }

        RemainDays--;
        if (RemainDays <= 0)
        {
            _isWaitingFinalRestore = true;
        }
    }

    private void OnPlantMaturing(PlantMaturingEventArgs args)
    {
        Plant plant = args.plant;
        if (plant == null || plant.UI == null)
            return;

        // 本轮已经加过（每天只加一次）
        if (!_affected.Add(plant))
            return;

        plant.growthTime += 1;
        plant.UI?.UpdateInfos();
        MainPlaying.Instance.UpdateUIs();
    }

    private void RecoverPlants()
    {
        // 已死植物（UI 被置空）不能再改数据/刷 UI，直接丢弃记录
        _affected.RemoveWhere(p => p == null || p.UI == null);

        foreach (var p in _affected)
        {
            //还原同样走 ReduceGrowthTime：保证成长值至少为1，且降低后水量够了会立即成熟一次
            p.ReduceGrowthTime(1);
            if (p.UI != null) p.UI.UpdateInfos();
        }

        // 还原完必须清空，否则下一轮会被重复还原
        _affected.Clear();
    }

    public override void End()
    {
        base.End();
    }
}
