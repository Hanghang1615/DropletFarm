/// <summary>
/// 兰花土：绿色品质，价格15，唯一<br/>
/// <b>娇贵被移除的概率：普通浇水 75%→40%，滋养浇水 10%→5%</b>（<b>全局生效</b>，不分流派）<br/>
/// <br/>
/// <b>为什么这里没有任何事件订阅</b>：概率不是「加在植物身上的一层」，而是
/// <see cref="DelicateBuff.ChanceFor"/> 每次现算时去问「遗物栏里有没有兰花土」。<br/>
/// 所以买下 / 卖掉都<b>自动生效 / 自动失效</b>，不需要登记也不需要撤销，
/// 也不会像静态变量那样跨局泄漏。本类只需要把类型、名字、价格报上去即可。
/// </summary>
public class OrchidSoilRelic : Relic
{
    public OrchidSoilRelic() : base(RelicType.OrchidSoil, "兰花土", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"娇贵被移除的概率下降：普通浇水{DelicateBuff.BaseLoseChance * 100f:F0}%→{DelicateBuff.OrchidSoilLoseChance * 100f:F0}%，滋养浇水{DelicateBuff.NutrientLoseChance * 100f:F0}%→{DelicateBuff.OrchidSoilNutrientLoseChance * 100f:F0}%。";
}
