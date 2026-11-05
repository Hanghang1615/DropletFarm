using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 塑料化：立即将一株随机非白色植物变为塑料植物<br/>
/// <br/>
/// 「立即」按本项目既有惯例处理（同瘟疫 / 季风 / 争抢）：<br/>
/// 抽到时不动作，**新的一天开始时**（AfterOneDayStart）执行一次，然后当天结束时退订消失。<br/>
/// <br/>
/// 细节：<br/>
/// - 目标只从**非白色**存活植物里抽，所以不会踩到塑料植物自己的免死。<br/>
/// - 变形走 <see cref="MainPlaying.ChangePlant"/>，会发布「种下」事件，光环/遗物能正常重算。<br/>
/// - 抽到的目标原本就是塑料植物的情况不会出现（塑料植物是白色，已被排除）。
/// </summary>
public class Plasticize_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Plasticize;

    public override string DisasterName => "塑料化";
    public override string Description => "立即将一株非白色植物变为塑料植物";
    public override bool IsInstant => true;

    public override int RemainDays { get; set; } = 0;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Subscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
    }

    /// <summary>新的一天：执行一次变形</summary>
    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //收集非白色存活植物
        List<Plant> candidates = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.rarity == Rarity.White) continue;

                candidates.Add(p);
            }
        }

        if (candidates.Count == 0) return;

        Plant target = candidates[Random.Range(0, candidates.Count)];
        Plant plastic = PlantFactory.Instance.GetPlant(PlantType.PlasticPlant);

        mpp.ChangePlant(target, plastic);
    }

    /// <summary>当天结束：结束灾难，保证提示能显示一整天</summary>
    private void OnAfterDayEnd(AfterOneDayEndEventArgs args)
    {
        End();
    }

    /// <summary>退订放在这里：自然到期和强制清掉两条路都不留订阅</summary>
    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Unsubscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);

        base.End();
    }
}
