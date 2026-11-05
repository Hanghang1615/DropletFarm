/// <summary>
/// 臭臭花：花类，绿色品质，价格8，成长值2，金币值4<br/>
/// 上下左右 4 格植物的成长值和金币值各 -1（成长值最低为1；离开范围或臭臭花被移除时还原）<br/>
/// <br/>
/// 效果由 <see cref="BuffType.StinkFlowerEffect"/> 表达（成长值 -1 是好事、金币 -1 是坏事，
/// 好坏参半所以叫「效果」）。
/// </summary>
public class StinkFlowerPlant : AuraPlant
{
    public StinkFlowerPlant() : base(name: "臭臭花", PlantType.StinkFlower, growthTime: 2, coin: 4, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，上下左右4格植物的成长值和金币值各-1（成长值最低为1）。";

    protected override BuffType AuraType => BuffType.StinkFlowerEffect;
}
