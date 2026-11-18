using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 魔咒：灾难期间，玩家手动浇的那株植物<b>不会生长</b>，这 1 次生长改为随机流向另一株植物<br/>
/// <br/>
/// 细节：<br/>
/// - 走 <see cref="PlantWateredEventArgs"/> 的<b>生长前否决钩子</b>（同遗物「汇流」）：
///   把 <c>CanWater</c> 置 false，被点的那株不 water++、不飘字、不判成熟。<br/>
/// - 改道用 <see cref="WaterSource.None"/>：<b>非玩家来源</b>，否则本灾难会否决自己的改道 → 无限递归。<br/>
/// - 只响应玩家手动浇水；蘑菇 / 滋养 / 系统生长不受影响。<br/>
/// - 场上只有被点的这一株植物时<b>魔咒落空</b>（没有"别的植物"，让它正常生长）——
///   否则前期单植物阶段每天纯亏一瓢水，挫败感不成比例。<br/>
/// - 水滴照扣：玩家的 1 滴水确实花出去了，只是喂给了别的植物（"误导"而非"削减"，总生长量不变）。<br/>
/// - 同步改道是安全的：外层 <c>WaterOnce</c> 在 publish 之后会重新检查
///   <c>CanWater / UI</c>，即便改道连锁弄死了被点的那株也能正确返回。
/// </summary>
public class Curse_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Curse;

    public override string DisasterName => "魔咒";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：你浇的植物不会生长，这1次生长会随机喂给另一株植物。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantWateredEventArgs>(OnPlantWatered);
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantWateredEventArgs>(OnPlantWatered);
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        base.End();
    }

    /// <summary>新的一天：先扣天数，过完最后一天就收尾（同变异模式）</summary>
    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        if (TickDay())
        {
            End();
        }
    }

    /// <summary>生长前钩子：玩家浇水的生长被改道给随机另一株</summary>
    private void OnPlantWatered(PlantWateredEventArgs e)
    {
        //只管玩家手动浇水；已被别的效果（汇流等）否决的不重复结算
        if (!e.water.isPlayerWater) return;
        if (!e.CanWater) return;

        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //快照「除被点这株外」的存活植物
        List<Plant> others = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p == e.plant) continue;

                others.Add(p);
            }
        }

        //只有被点这一株：魔咒落空，正常生长
        if (others.Count == 0) return;

        //1) 否决被点那株的生长（不 water++、不成熟）
        e.CanWater = false;

        //2) 改道：随机另一株生长 1 次
        //   ⚠ 必须用非玩家来源，否则这次生长会再次进入本回调形成无限递归
        Plant target = others[Random.Range(0, others.Count)];
        target.WaterOnce(WaterSource.None, this);
    }
}
