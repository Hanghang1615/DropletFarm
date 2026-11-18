using UnityEngine;

/// <summary>
/// 长叶兰：兰类，绿色品质，售价8，成长值20，金币值5<br/>
/// <b>非滋养浇水时获得 1 层滋养；滋养浇水时永久减少 1 点基础成长值（最低为 1）</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「非滋养浇水」= 玩家浇水 / 蘑菇浇水 / 灾难逼迫成长等一切非滋养来源的成长，每次 +1 层滋养。<br/>
/// - 滋养层数在<b>每天开始时</b>逐层兑现成「浇一次水」，每次兑现都走这里 → 扣 1 点成长值。<br/>
/// - 扣成长值走 <see cref="Plant.ReduceGrowthTime"/>：保底 1，且水量已够时会当场成熟。<br/>
/// - 于是它会自我加速：存滋养 → 次日兑现 → 成长值变低 → 更快成熟。
/// </summary>
public class LongLeafOrchidPlant : Plant
{
    /// <summary>每次非滋养浇水获得几层滋养</summary>
    private const int NutrientLayersPerGrow = 1;

    /// <summary>每次滋养浇水减少多少基础成长值</summary>
    private const int GrowthReducePerNutrient = 1;

    public LongLeafOrchidPlant() : base(name: "长叶兰", PlantType.LongLeafOrchid, growthTime: 20, coin: 5, price: 8)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币；非滋养浇水时获得{NutrientLayersPerGrow}层滋养，滋养浇水时成长值永久-{GrowthReducePerNutrient}（最低为1）。";

    public override bool WaterOnce(WaterSource waterFrom = default, object source = null)
    {
        bool grew = base.WaterOnce(waterFrom, source);

        //没长成（被否决 / 到今日上限），什么都不做
        if (!grew) return false;

        //生长过程中可能已被弄死（如被吞噬）
        if (UI == null) return true;

        if (waterFrom.isNutrientWater)
        {
            //滋养兑现：永久扣基础成长值（保底 1，水量够了会当场成熟）
            ReduceGrowthTime(GrowthReducePerNutrient);
        }
        else
        {
            //其它任何来源的成长都存 1 层滋养，留到明天开始时兑现
            buffs.Add(BuffType.Nutrient, null, NutrientLayersPerGrow);
        }

        return true;
    }
}
