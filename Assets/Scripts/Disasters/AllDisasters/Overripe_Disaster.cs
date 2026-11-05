using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 熟过头：灾难期间每天第一株成熟的非白色植物死亡<br/>
/// <br/>
/// 细节：<br/>
/// - **先发钱再死亡**：植物在 <see cref="Plant.Maturing"/> 里已经把金币加进钱包、并发出
///   <see cref="PlantMaturingEventArgs"/>，本灾难在这个事件里杀它，所以那一次的金币照拿。<br/>
/// - **每天只杀一株**：用 <see cref="_killedToday"/> 标记，<see cref="OnBeforeDayStart"/> 每天清零。<br/>
/// - 用 BeforeOneDayStart 清零而不是 AfterOneDayStart：开局时龙宫果/番果之类的自动成熟
///   发生在 AfterOneDayStart，必须让它们算进「今天的第一株」。<br/>
/// - 天数在 <see cref="OnBeforeDayEnd"/> 递减，避开与「一天开始时自动成熟」的执行顺序问题。
/// </summary>
public class Overripe_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Overripe;

    public override string DisasterName => "熟过头";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天第一株成熟的非白色植物死亡。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>今天是否已经杀过一株了</summary>
    private bool _killedToday;

    public override void Activate()
    {
        base.Activate();
        mp.eventAggregator.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        mp.eventAggregator.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
        mp.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    public override void End()
    {
        UnsubscribeAll();
        base.End();
    }

    private void UnsubscribeAll()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    /// <summary>新的一天：恢复「今天还没杀过」</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        _killedToday = false;
    }

    /// <summary>一天结束：扣天数，减到 0 就结束灾难</summary>
    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        RemainDays--;

        if (RemainDays <= 0)
        {
            End();
        }
    }

    private void OnPlantMaturing(PlantMaturingEventArgs args)
    {
        if (_killedToday) return;

        Plant target = args.plant;
        if (target == null || target.UI == null) return;

        //只对非白色植物生效（白色：玉米/杂草/孢子/菟丝子/吞金蔓/塑料植物）
        if (target.rarity == Rarity.White) return;

        //先占位再动手：RemovePlant 会触发连锁成熟，防止同一批里再杀第二株
        _killedToday = true;

        //真死（走 RemovePlant：免死会在这里生效，塑料植物是白色所以本来也不会进来）
        mp.RemovePlant(target);
    }
}
