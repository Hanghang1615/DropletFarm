using UnityEngine;

/// <summary>
/// 冰淇淋：绿色品质，价格15，唯一<br/>
/// <b>每天没用完的水保留到第二天</b><br/>
/// <br/>
/// 实现方式说明：<br/>
/// 效果不在本类里实现，而是改在 <see cref="MainPlaying.OneDayStart"/> ——<br/>
/// 原本每天固定 `waterCount = waterInOneDay`（直接重置成 10）；<br/>
/// 持有本遗物时改成 `waterCount = waterCount + waterInOneDay`（剩下的 + 新的 10）。<br/>
/// <br/>
/// 所以本类只需要保证「持有状态」能被 `MainPlaying.IsRelicOwned` 查到
/// （`AddRelic` 会先放进 relics 再 Activate），并在生效/失效时刷一下水文本。
/// </summary>
public class IceCreamRelic : Relic
{
    public IceCreamRelic() : base(RelicType.IceCream, "冰淇淋", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => "每天没用完的水保留到第二天。";

    public override void Activate()
    {
        MainPlaying.Instance?.RefreshWaterUI();
    }

    public override void Deactivate()
    {
        //卖掉的瞬间不用改水量（已经保留下来的水就是玩家的了），只刷一下文本
        MainPlaying.Instance?.RefreshWaterUI();
    }
}
