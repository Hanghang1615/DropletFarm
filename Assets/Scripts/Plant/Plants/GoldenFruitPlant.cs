using System.Collections.Generic;

/// <summary>
/// 黄金果：果类，蓝色品质，价格15，成长值5，金币值3<br/>
/// 上下左右 4 格的果类植物获取金币值 +3（离开范围或黄金果被移除时还原）<br/>
/// <br/>
/// 效果由 <see cref="BuffType.GoldenFruitGain"/> 表达（每层 +3 金币，纯正效果）。
/// </summary>
public class GoldenFruitPlant : AuraPlant
{
    public GoldenFruitPlant() : base(name: "黄金果", PlantType.GoldenFruit, growthTime: 5, coin: 3, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，上下左右4格的果类植物获取金币值+3。";

    protected override BuffType AuraType => BuffType.GoldenFruitGain;

    /// <summary>只影响果类</summary>
    protected override bool AcceptTarget(Plant p)
        => p != null && p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
}
