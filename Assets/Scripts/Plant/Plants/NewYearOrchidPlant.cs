using UnityEngine;

/// <summary>
/// 报岁兰：兰类，绿色品质，售价10，成长值3，金币值3<br/>
/// <b>成熟时，自身获得 1 层滋养，然后按「当前滋养总层数 ÷2 向下取整」获得等量层数的娇贵</b><br/>
/// <br/>
/// 细节：<br/>
/// - 先 +1 层滋养，再结算娇贵（所以本次成长的那 1 层也算进去）。<br/>
/// - <b>不消耗滋养</b>：每次成熟都按当前总层数重新结算并继续累加，滋养越厚娇贵涨得越快。<br/>
/// - 滋养在每天开始时会被兑现清空，所以同一天内连续成熟才是娇贵的主要来源。
/// </summary>
public class NewYearOrchidPlant : Plant
{
    /// <summary>每次成熟给自身几层滋养</summary>
    private const int SelfNutrientLayers = 1;

    /// <summary>每多少层滋养换 1 层娇贵</summary>
    private const int NutrientPerDelicate = 2;

    public NewYearOrchidPlant() : base(name: "报岁兰", PlantType.NewYearOrchid, growthTime: 3, coin: 3, price: 10)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，自身获得{SelfNutrientLayers}层滋养，并每有{NutrientPerDelicate}层滋养就获得1层娇贵。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;
        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        //1) 先加滋养
        buffs.Add(BuffType.Nutrient, null, SelfNutrientLayers);

        //2) 再按当前总层数结算娇贵（不消耗滋养，每次成熟都累加）
        int layers = buffs.GetStack(BuffType.Nutrient) / NutrientPerDelicate;
        if (layers > 0) buffs.Add(BuffType.Delicate, null, layers);

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance?.eventAggregator.Publish(ref e);
    }
}
