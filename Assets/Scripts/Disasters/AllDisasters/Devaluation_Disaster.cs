using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 贬值：灾难期间所有植物金币获取量-1<br/>
/// <br/>
/// 加成走 <see cref="BuffType.DevaluationCurse"/>（来源 = 本灾难），
/// 灾难一开始对场上所有植物挂上，之后新种下的植物靠种下事件补挂，结束时一次撤销。
/// </summary>
public class Devaluation_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Devaluation;

    public override string DisasterName => "贬值";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：所有植物金币获取量-1。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //灾难一开始就对场上所有植物生效，不用等到第二天
        ForEachPlant(AddCurse);

        base.Activate();
    }

    /// <summary>给一株植物挂上贬值诅咒（Add 内部会刷 UI，并按新成长值检查「水够就成熟」）</summary>
    private void AddCurse(Plant p) => p.buffs.Add(BuffType.DevaluationCurse, this, 1);

    /// <summary>灾难期间新种下 / 生成的植物也要贬值</summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e) => AddCurse(e.plant);

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾（End 里撤销诅咒），不再算一次生效
        if (!TickDay()) return;

        End();
    }

    /// <summary>
    /// 结束：撤销本灾难挂在所有植物上的诅咒，并退订全部事件
    /// </summary>
    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);

        RemoveAllBuffsOfMine();

        base.End();
    }
}
