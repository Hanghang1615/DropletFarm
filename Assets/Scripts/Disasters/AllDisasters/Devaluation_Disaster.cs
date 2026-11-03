using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 贬值：灾难期间所有植物金币获取量-1<br/>
/// 只在灾难开始那一刻对场上植物生效一次，之后新出现的植物靠种下事件补扣，
/// 结束时按「实际扣掉的量」精确还原（原本就是0金币的植物不会被凭空加回来）
/// </summary>
public class Devaluation_Disaster : DisasterBase
{
    public override string DisasterName => "贬值";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：所有植物金币获取量-1。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>
    /// 每株植物实际被扣掉的金币数（用于精确还原）<br/>
    /// 不用 HashSet 是因为「coin 已经是0」的植物扣0，结束时不能 +1
    /// </summary>
    private readonly Dictionary<Plant, int> _deducted = new();

    public override void Activate()
    {
        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        mp.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //灾难一开始就对场上所有植物生效，不用等到第二天
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                ApplyTo(mp.plants[y][x]);
            }
        }

        base.Activate();
    }

    /// <summary>
    /// 给一株植物扣1金币（每株只扣一次；coin为0时记扣0，结束时不会凭空加回）
    /// </summary>
    private void ApplyTo(Plant p)
    {
        if (p == null) return;
        if (_deducted.ContainsKey(p)) return;

        //统一走 ReduceCoin：金币不会被扣成负数，返回值就是实际扣减量，正好拿来记账
        int applied = p.ReduceCoin(1);
        _deducted[p] = applied;

        p.UI?.UpdateInfos();
    }

    /// <summary>
    /// 灾难期间新种下/生成的植物也要贬值
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        ApplyTo(e.plant);
    }

    /// <summary>
    /// 死掉的植物不用还原，直接从记录里移除，避免残留引用
    /// </summary>
    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        if (e.plant != null) _deducted.Remove(e.plant);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾（End 里精确还原金币），不再算一次生效
        if (!TickDay()) return;

        End();
    }

    /// <summary>
    /// 结束：精确还原所有还活着的植物，并退订全部事件
    /// </summary>
    public override void End()
    {
        mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        mp.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        mp.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);

        foreach (var kv in _deducted)
        {
            Plant p = kv.Key;
            if (p == null || p.UI == null) continue;   //已经死掉的植物不用管

            p.coin += kv.Value;
            p.UI.UpdateInfos();
        }
        _deducted.Clear();

        base.End();
    }
}
