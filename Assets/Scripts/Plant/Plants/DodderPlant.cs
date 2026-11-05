/// <summary>
/// 菟丝子：白色品质，无流派，售价1，成长值5，金币值2<br/>
/// 上下左右 4 格植物的成长值 +1（宿主离开/死亡时精确还原）<br/>
/// <br/>
/// 效果由 <see cref="BuffType.DodderCurse"/> 表达（成长值越高越难成熟，对被影响者是坏事，
/// 所以叫「诅咒」）。
/// </summary>
public class DodderPlant : AuraPlant
{
    public DodderPlant() : base(name: "菟丝子", PlantType.Dodder, growthTime: 5, coin: 2, price: 1, rarity: Rarity.White)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，上下左右4格植物的成长值+1。";

    protected override BuffType AuraType => BuffType.DodderCurse;
}
