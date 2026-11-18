using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 争抢：立即将一个植物（含白色）变为菟丝子<br/>
/// <br/>
/// 「立即」按本项目既有惯例处理（同瘟疫 / 季风）：<br/>
/// 抽到时不动作，**新的一天开始时**（AfterOneDayStart）执行一次，然后当天结束时退订消失。<br/>
/// <br/>
/// 细节：<br/>
/// - 目标从**全部存活植物**里抽（白色也可以，用户指定）。塑料植物等可能被免死/叶子伞替死挡下，
///   属于正常机制。<br/>
/// - 变形走 <see cref="MainPlaying.ChangePlant"/>，会发布「种下」事件，光环/遗物能正常重算。<br/>
/// - 若抽到的目标本身已经是菟丝子，就换一株；全场都没得换则什么都不做。
/// </summary>
public class Scramble_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Scramble;

    public override string DisasterName => "争抢";
    public override string Description => "立即将1株植物变为菟丝子";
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

        //收集不是菟丝子的存活植物（白色也可以被选中，用户指定）
        List<Plant> candidates = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.type == PlantType.Dodder) continue;

                candidates.Add(p);
            }
        }

        if (candidates.Count == 0) return;

        Plant target = candidates[Random.Range(0, candidates.Count)];
        Plant dodder = PlantFactory.Instance.GetPlant(PlantType.Dodder);

        mpp.ChangePlant(target, dodder);
    }

    /// <summary>当天结束：退订并结束，保证提示能显示一整天</summary>
    private void OnAfterDayEnd(AfterOneDayEndEventArgs args)
    {
        End();
    }

    /// <summary>
    /// 退订放在这里：不管是自然到期还是被强制清掉，都不会留下订阅
    /// </summary>
    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Unsubscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);

        base.End();
    }
}
