using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 谣言：灾难期间只倒计时、没有任何效果；**灾难结束时**把「成熟次数最多的那株植物」
/// 的生长值改为 5、基础金币改为 2<br/>
/// <br/>
/// 细节：<br/>
/// - 成熟次数按**灾难持续的这 3 天累计**统计（自己订阅 <see cref="PlantMaturingEventArgs"/> 记，
///   因为 <see cref="Plant.MatureCount"/> 每天开始会被重置成 0，不能直接用）。<br/>
/// - **不排除白色**：白色植物也可以是成熟最多的一株（用户确认）。<br/>
/// - 并列最多时**随机选一株**。<br/>
/// - 灾难期间场上植物全是新种的、一次都没成熟过时，退回「从全场存活植物里随机挑一株」。<br/>
/// - 改的是**基础 coin**（遗物/光环加成照旧叠在上面），改完会调
///   <see cref="Plant.CheckMatureAfterGrowthTimeReduced"/>，避免成长值变小后水早就够了却不成熟。<br/>
/// - 天数在 <see cref="OnBeforeDayEnd"/> 递减：灾难期间完整跨过 3 天的成熟结算，第 3 天结束时才动手。
/// </summary>
public class Rumor_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Rumor;

    public override string DisasterName => "谣言";
    public override string Description => $"灾难剩余{DisplayRemainDays}天，结束时：成熟次数最多的植物成长值改为5、金币改为2。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>灾难期间每株植物的累计成熟次数</summary>
    private readonly Dictionary<Plant, int> _maturingCount = new();

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);

        _maturingCount.Clear();

        base.End();
    }

    /// <summary>累计每株的成熟次数</summary>
    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        if (e.plant == null) return;

        _maturingCount.TryGetValue(e.plant, out int count);
        _maturingCount[e.plant] = count + 1;
    }

    /// <summary>一天结束：扣天数，减到 0 时动手改植物，然后结束灾难</summary>
    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        RemainDays--;

        if (RemainDays > 0) return;

        ApplyCurse();
        End();
    }

    /// <summary>
    /// 找出成熟次数最多的植物（并列随机），把它的成长值改成 5、基础金币改成 2
    /// </summary>
    private void ApplyCurse()
    {
        List<Plant> top = new();
        int max = -1;

        foreach (var kv in _maturingCount)
        {
            Plant p = kv.Key;
            if (p == null || p.UI == null) continue;   //已经死了的不参与

            if (kv.Value > max)
            {
                max = kv.Value;
                top.Clear();
                top.Add(p);
            }
            else if (kv.Value == max)
            {
                top.Add(p);
            }
        }

        //灾难期间一株都没成熟过（或记录里的都死光了）：退回从全场存活植物里随机
        if (top.Count == 0)
        {
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p == null || p.UI == null) continue;

                    top.Add(p);
                }
            }
        }

        if (top.Count == 0) return;

        Plant chosen = top[Random.Range(0, top.Count)];

        chosen.growthTime.baseValue = 5;
        chosen.coin.baseValue = 2;

        //成长值变小可能让已有的水突然够用
        chosen.CheckMatureAfterGrowthTimeReduced();

        chosen.UI?.UpdateInfos();
        mp.UpdateUIs();
    }
}
