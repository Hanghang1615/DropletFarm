using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 叶子伞：绿色品质，无流派，售价6，成长值2，金币值2<br/>
/// <b>周围 8 格植物死亡时，阻挡其死亡并使自身死亡</b><br/>
/// <br/>
/// 实现要点（全部在 <see cref="MainPlaying.RemovePlant"/> / <see cref="MainPlaying.ChangePlant"/> 里完成）：
/// <list type="bullet">
/// <item>拦截点必须在 <see cref="Plant.Destroy"/> **之前**：Destroy 会先置空 UI 再发死亡事件，
///       之后再拦就只剩 UI 已空却还在网格里的僵尸对象。</item>
/// <item><b>先于植物自己的免死</b>：塑料植物旁边站着一株叶子伞时，叶子伞先顶，塑料植物的免死留到以后。</item>
/// <item><b>多株叶子伞同时相邻时随机挑一株</b>。</item>
/// <item><b>只传导一层</b>：叶子伞因替死而死时，它自己的死亡不能再被别的叶子伞挡下
///       （否则两株相邻叶子伞会互相救、无限递归）。由调用方的 allowSubstitute 参数保证。</item>
/// <item><b>被「替换」时也是替身</b>：灾难把某株植物变成别的东西（争抢 / 变异 / 塑料化 / 夺舍）、
///       或者植物自己变形（神秘草）时，新植物会种到叶子伞原来的格子，被救的植物原地不动。</item>
/// <item><b>除草剂也算死亡</b>：玩家铲除叶子伞旁边的植物时，叶子伞同样会替死。</item>
/// </list>
/// </summary>
public class LeafUmbrellaPlant : Plant
{
    public LeafUmbrellaPlant() : base(name: "叶子伞", PlantType.LeafUmbrella, growthTime: 2, coin: 2, price: 6, rarity: Rarity.Green)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，周围8格植物死亡时，阻挡其死亡并使自身死亡。";

    /// <summary>
    /// 是否愿意替相邻植物死。<br/>
    /// 距离由调用方保证（只在自己的 8 邻里问），这里只需要排除掉自己和已经死掉的自己。
    /// </summary>
    public override bool CanSubstituteDeath(Plant dying)
    {
        //自己已经被销毁（同一批连锁里刚死过）：不再挡
        if (UI == null) return false;

        //理论上调用方不会拿自己来问，这里再防一层
        if (dying == null || dying == this) return false;

        return true;
    }
}
