using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 嫉妒：灾难期间，植物<b>每天第一次成熟后</b>生长值 +1，第二天还原<br/>
/// <br/>
/// 加成走 <see cref="BuffType.EnvyCurse"/>（来源 = 本灾难）。<br/>
/// <b>「今天已经加过」直接问 Buff 表</b>（<c>buffs.Has(EnvyCurse)</c>），不再自己维护 HashSet ——
/// 这样无论成熟发生在一天的哪个阶段（包括 <see cref="MainPlaying.OneDayEnd"/> 之后补跑的水队列），
/// 下一次重置都会把所有还挂着的诅咒一起摘掉，不会出现成长值永久 +1 泄漏。
/// </summary>
public class Envy_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Envy;

    public override string DisasterName => "嫉妒";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：植物每天第一次成熟后成长值+1，第二天重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    private bool _isWaitingFinalRestore;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //开局：先撤销上一轮的全部诅咒
        RemoveAllBuffsOfMine();

        if (_isWaitingFinalRestore)
        {
            var agg = MainPlaying.Instance.eventAggregator;
            agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);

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
        if (plant == null || plant.UI == null) return;

        //本轮已经加过（每天只加一次）
        if (plant.buffs.Has(BuffType.EnvyCurse)) return;

        //Add 内部会刷 UI，并按新成长值检查「水够就成熟」
        plant.buffs.Add(BuffType.EnvyCurse, this, 1);
    }
}
