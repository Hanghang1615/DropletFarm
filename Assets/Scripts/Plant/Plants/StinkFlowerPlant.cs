using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 臭臭花：花类，绿色品质，价格8，成长值2，金币值4<br/>
/// 上下左右4格植物的成长值和金币值各 -1（成长值最低为1；离开范围或臭臭花被移除时还原）
/// </summary>
public class StinkFlowerPlant : Plant
{
    /// <summary>
    /// 对周围植物扣减的成长值
    /// </summary>
    private const int GrowthReduce = 1;

    /// <summary>
    /// 对周围植物扣减的金币值
    /// </summary>
    private const int CoinReduce = 1;

    /// <summary>
    /// 光环（记录被扣减的植物，负责移动/死亡/移除时的还原）
    /// </summary>
    private StatAura aura;

    public StinkFlowerPlant() : base(name: "臭臭花", PlantType.StinkFlower, growthTime: 2, coin: 4, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{Coin}金币。种下后，上下左右4格植物的成长值和金币值各-1（成长值最低为1）。";

    public override void Summon()
    {
        //防止重复绑定
        aura?.Dispose();

        //成长值、金币值各 -1（StatAura 的增量是带符号的，减少传负数）
        aura = new StatAura(this, -GrowthReduce, -CoinReduce);
        aura.Subscribe();
    }

    public override void Destroy()
    {
        //先把影响还原回去，再走销毁流程（此时自己的 UI 还在，能正常刷新邻居界面）
        aura?.Dispose();
        aura = null;

        base.Destroy();
    }
}
