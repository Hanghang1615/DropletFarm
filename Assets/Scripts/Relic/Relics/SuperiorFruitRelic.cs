using UnityEngine;

/// <summary>
/// 优良果实：蓝色品质，价格30，唯一<br/>
/// <b>每天第一个成熟的果类植物，获取金币数 +3</b><br/>
/// <br/>
/// 细节：<br/>
/// - 用 `_triggeredToday` 标记「今天已经发过」，<see cref="OnBeforeDayStart"/> 每天清零。<br/>
/// - **同一株每天都第一个成熟就会每天 +1**（用户确认是永久递增）。<br/>
/// - 只看成熟事件里的 `plant`，所以水果成熟顺序完全由游戏进程决定。<br/>
/// - 加成走 <see cref="BuffType.SuperiorFruitGain"/>（来源 = 本遗物），卖遗物会回退。
/// </summary>
public class SuperiorFruitRelic : Relic
{
    /// <summary>每次触发增加的金币</summary>
    private const int CoinBonus = 3;

    /// <summary>今天是否已经触发过</summary>
    private bool triggeredToday;

    public SuperiorFruitRelic() : base(RelicType.SuperiorFruit, "优良果实", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每天第一个成熟的果类植物金币值永久+{CoinBonus}。";

    public override void Activate()
    {
        triggeredToday = false;

        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Deactivate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    /// <summary>新的一天：恢复「今天还没触发过」</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs e)
    {
        triggeredToday = false;
    }

    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        if (triggeredToday) return;

        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        //必须是果类
        if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Fruit)) return;

        //先置标记：下面加 Buff 可能连锁触发别的成熟
        triggeredToday = true;

        p.buffs.Add(BuffType.SuperiorFruitGain, this, CoinBonus);
    }
}
