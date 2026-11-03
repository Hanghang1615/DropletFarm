using UnityEngine;

/// <summary>
/// 蘑菇潜力：蓝色品质，价格30，唯一<br/>
/// <b>蘑菇类植物每日成熟上限增加 10 次</b>（30 → 40）<br/>
/// <br/>
/// 实现方式说明：<br/>
/// 效果本身**不在这个类里实现**，而是做成了 <see cref="Plant.MatureLimitPerDay"/> ——
/// 每次读取时现场判断「当前是不是蘑菇 + 是否持有本遗物」。<br/>
/// <br/>
/// 这样做的好处：<br/>
/// - **按当前类型实时生效**：植物被变形（换种族会换新实例）、或卖掉遗物，都立即恢复，不需要任何还原记账；<br/>
/// - 不会出现「遗物卖掉后还有植物残留 +10」这类状态泄漏。<br/>
/// <br/>
/// 本类只需要保证「持有状态」能被 `MainPlaying.IsRelicOwned` 查到（AddRelic 会先放进 relics 再 Activate），
/// 以及在生效/失效时刷新一下界面（成熟次数上限本身不在 UI 上显示，这里主要是稳妥起见）。
/// </summary>
public class MushroomPotentialRelic : Relic
{
    public MushroomPotentialRelic() : base(RelicType.MushroomPotential, "蘑菇潜力", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"蘑菇类植物每日成熟上限+{Plant.MushroomPotentialMatureBonus}次。";

    public override void Activate()
    {
        //效果由 Plant.MatureLimitPerDay 现场判定，这里只需要刷新一下界面
        MainPlaying.Instance?.UpdateUIs();
    }

    public override void Deactivate()
    {
        MainPlaying.Instance?.UpdateUIs();
    }
}
