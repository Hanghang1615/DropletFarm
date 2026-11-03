using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 菟丝子：白色品质，无流派，售价1，成长值5，金币值2<br/>
/// 上下左右 4 格植物的成长值 +1（宿主离开/死亡时精确还原）
/// </summary>
public class DodderPlant : Plant
{
    /// <summary>
    /// 给周围植物增加的成长值
    /// </summary>
    private const int NeighborGrowthBonus = 1;

    /// <summary>
    /// 光环：记录被加成的植物，负责移动/死亡/移除时的还原
    /// </summary>
    private StatAura aura;

    public DodderPlant() : base(name: "菟丝子", PlantType.Dodder, growthTime: 5, coin: 2, price: 1, rarity: Rarity.White)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description =>
        $"成熟时获得{Coin}金币。种下后，上下左右4格植物的成长值+{NeighborGrowthBonus}。";

    public override void Summon()
    {
        //防止重复绑定
        aura?.Dispose();

        //只加成长值、不加金币；默认范围就是上下左右4格，不含自己
        aura = new StatAura(this, NeighborGrowthBonus, 0);
        aura.Subscribe();
    }

    public override void Destroy()
    {
        //先把影响还原回去，再走销毁流程
        aura?.Dispose();
        aura = null;

        base.Destroy();
    }
}
