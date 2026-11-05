using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 夺舍：灾难期间每天**第一株被玩家浇水的非白色植物**变成吞金蔓<br/>
/// <br/>
/// 细节：<br/>
/// - 用 <see cref="PlayerWateredPlantEventArgs"/> 判定「玩家浇水」（连锁传播的水不算，因为
///   那个事件只在 <see cref="MainPlaying.PlayerWaterPlant"/> 手动浇水入口发布）。<br/>
/// - **白色被浇水不消耗名额**：白色植物直接跳过，继续等下第一株非白色。<br/>
/// - 浇水后已经死掉的（成熟即死的彼岸花/孢子、狗尾草金币归零等）也跳过，不算名额。<br/>
/// - 已经是吞金蔓的也跳过（变了没意义），不算名额。<br/>
/// - **每天只夺舍 1 株**：用 <see cref="_possessedToday"/> 标记，<see cref="OnBeforeDayStart"/> 每天清零。<br/>
/// - 天数在 <see cref="OnBeforeDayEnd"/> 递减：效果发生在白天，这样正好生效 2 个白天。
/// - 2026-10-31：持续时间由 3 天改为 **2 天**（玩家反馈太强）。
/// </summary>
public class Possession_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Possession;

    public override string DisasterName => "夺舍";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天第一株被玩家浇水的非白色植物变为吞金蔓。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 2;

    public override int DurationDays => 2;

    /// <summary>今天是否已经夺舍过一株了</summary>
    private bool _possessedToday;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
        agg.Subscribe<PlayerWateredPlantEventArgs>(OnPlayerWateredPlant);
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
        agg.Unsubscribe<PlayerWateredPlantEventArgs>(OnPlayerWateredPlant);

        base.End();
    }

    /// <summary>新的一天：恢复「今天还没夺舍过」</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        _possessedToday = false;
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

    /// <summary>
    /// 玩家浇水后：如果是今天第一株非白色植物，就把它变成吞金蔓
    /// </summary>
    private void OnPlayerWateredPlant(PlayerWateredPlantEventArgs e)
    {
        if (_possessedToday) return;

        Plant target = e.plant;

        //浇水过程中已经死了（成熟即死 / 金币归零枯死等）：不算名额，继续等下一株
        if (target == null || target.UI == null) return;

        //白色被浇水不消耗名额
        if (target.rarity == Rarity.White) return;

        //本来就是吞金蔓：变了没意义，也不算名额
        if (target.type == PlantType.CoinDevourVine) return;

        //先置标记再变形：ChangePlant 会发布死亡/种下事件，可能连锁触发别的回调
        _possessedToday = true;

        Plant devourVine = PlantFactory.Instance.GetPlant(PlantType.CoinDevourVine);
        mp.ChangePlant(target, devourVine);
    }
}
