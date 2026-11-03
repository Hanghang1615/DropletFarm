using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 黄金果：果类，蓝色品质，价格15，成长值5，金币值3<br/>
/// 上下左右4格的果类植物获取金币值 +3（离开范围或黄金果被移除时还原）<br/>
/// 直接复用通用的 NeighborStatAura：增量传正数就是加成，再传个筛选条件限定「只影响果类」
/// </summary>
public class GoldenFruitPlant : Plant
{
    /// <summary>
    /// 对周围果类植物增加的金币值
    /// </summary>
    private const int CoinBonus = 3;

    private StatAura aura;

    public GoldenFruitPlant() : base(name: "黄金果", PlantType.GoldenFruit, growthTime: 5, coin: 3, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{Coin}金币。种下后，上下左右4格的果类植物获取金币值+{CoinBonus}。";

    public override void Summon()
    {
        //防止重复绑定
        aura?.Dispose();

        //成长值不变，金币值 +3，只影响果类
        aura = new StatAura(this, 0, CoinBonus, IsFruit);
        aura.Subscribe();
    }

    public override void Destroy()
    {
        //先把加成还原回去，再走销毁流程（此时自己的 UI 还在，能正常刷新邻居界面）
        aura?.Dispose();
        aura = null;

        base.Destroy();
    }

    private static bool IsFruit(Plant p)
    {
        return p != null && p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
