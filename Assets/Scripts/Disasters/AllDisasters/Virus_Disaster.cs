using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 病毒：激活时随机 1 株植物获得 1 层病毒；持续 5 天，倒计时结束<b>全部清空</b><br/>
/// <br/>
/// 细节：<br/>
/// - 病毒 debuff 见 <see cref="VirusCurseBuff"/>：每层金币 -1；每天开始时宿主 +1 层，
///   并传染四周 4 格里<b>还没有病毒</b>的植物（已带毒的不叠加，防滚雪球）。<br/>
///   → 不处理的话指数扩散，处理办法就是赶紧杀掉感染株（叶子伞/免死会挡的除外）。<br/>
/// - 倒计时 5 天走 <see cref="DisasterBase.DisplayRemainDays"/>，玩家在灾难提示里能看见还剩几天清空。<br/>
/// - 收尾双保险：<br/>
///   ① 正常路径——最后一天开局 <see cref="DisasterBase.TickDay"/> 过完，本灾难 <see cref="End"/> 里
///   <see cref="RemoveAllBuffsOfMine"/> 一次摘干净；<br/>
///   ② 兜底——Buff 自己每天开始时检查「病毒灾难还在不在」，不在就自删
///   （防灾难被异常路径移除时 debuff 泄漏，同嫉妒的修复思路）。<br/>
/// - 激活时机：TrySpawnDisaster（OneDayEnd 末尾）→ 当场随机感染 1 株；
///   场上没有存活植物时什么都不发生（灾难照常倒计时）。<br/>
/// - 传染来源统一 = 本灾难实例，所以 End 的 RemoveAllFrom 能连子株一起撤销。
/// </summary>
public class Virus_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Virus;

    public override string DisasterName => "病毒";
    public override string Description =>
        $"灾难剩余{DisplayRemainDays}天：病毒每天+1层并传染四周，每层金币值-1；倒计时结束全部清空。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 5;

    public override int DurationDays => 5;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //当场感染随机 1 株
        InfectRandomPlant();
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //把本灾难施加的全部病毒摘干净（含传染出去的子层）
        RemoveAllBuffsOfMine();

        base.End();
    }

    /// <summary>
    /// 每天开始（<b>最前面</b>，早于滋养日结 / 番果催熟）：统一结算病毒的 +1 层与传染<br/>
    /// <br/>
    /// ⚠ 为什么由灾难驱动而不是 Buff 自己的 OnDayStart：
    /// OneDayStart 是按格子顺序逐株通知的，若让新感染的邻居当场又 +1 又传染，
    /// 一个早上就能沿遍历顺序级联铺满全场，扩散速度取决于遍历顺序 —— 必须避免。<br/>
    /// 这里<b>先快照当前带毒株</b>，只对快照里的执行：今天刚被传染的从明天才开始发作。
    /// </summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //1) 快照：现在带病毒（本灾难来源）的存活植物
        List<Plant> infected = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.buffs.GetStack(BuffType.VirusCurse, this) <= 0) continue;

                infected.Add(p);
            }
        }

        //2) 每株带毒者：自身 +1 层，并给四周 4 格「还没有病毒」的植物各传染 1 层
        //   （Add 会改金币，可能连锁弄死植物——狗尾草归零枯死——所以每个都要重新确认存活）
        //   ⚠ 传染只给**未感染**的植物：已带毒的不会因邻居传染叠加层数，
        //   否则一片感染区每株每天被 N 个邻居各叠一层，扩散会滚雪球（用户 2026-11-17 指定）
        foreach (Plant p in infected)
        {
            if (p == null || p.UI == null) continue;

            p.buffs.Add(BuffType.VirusCurse, this, 1);

            foreach (Plant n in p.Get4Neighbors())
            {
                if (n == null || n.UI == null) continue;

                //已经有病毒的（含今天刚被别的感染株传染的）不再叠加
                if (n.buffs.GetStack(BuffType.VirusCurse, this) > 0) continue;

                n.buffs.Add(BuffType.VirusCurse, this, 1);
            }
        }
    }

    /// <summary>新的一天：先扣天数，过完最后一天就收尾清毒</summary>
    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        if (TickDay())
        {
            End();
        }
    }

    /// <summary>随机 1 株存活植物挂 1 层病毒</summary>
    private void InfectRandomPlant()
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //先快照：Add 会改金币，可能连锁弄死植物（狗尾草归零枯死）
        List<Plant> candidates = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;

                candidates.Add(p);
            }
        }

        if (candidates.Count == 0) return;

        Plant target = candidates[Random.Range(0, candidates.Count)];
        target.buffs.Add(BuffType.VirusCurse, this, 1);
    }
}
