using UnityEngine;

/// <summary>
/// 鹤顶兰：兰类，蓝色品质，售价15，成长值2，金币值1<br/>
/// <b>每次被种下时获得 6 层娇贵；成熟时，自身每有 1 层娇贵就额外获得 1 金币</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「种下」走 <see cref="PlantPlantedEventArgs"/>：<b>原地替换、重复种植都算</b>，每次 +6 层（叠加）。<br/>
/// - 娇贵本身带消耗（普通浇水 75% / 滋养浇水 10% 掉 1 层），所以额外金币会随成长逐渐变少。<br/>
/// - 额外金币在<b>本次成熟清算前</b>取层数，成熟不会清掉娇贵。
/// </summary>
public class HoodedOrchidPlant : Plant
{
    /// <summary>每次种下获得几层娇贵</summary>
    private const int DelicateOnPlanted = 6;

    public HoodedOrchidPlant() : base(name: "鹤顶兰", PlantType.HoodedOrchid, growthTime: 2, coin: 1, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币；种下时获得{DelicateOnPlanted}层娇贵，成熟时自身每有1层娇贵额外获得1金币。";

    public override void Summon()
    {
        MainPlaying.Instance?.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlanted);
    }

    public override void Destroy()
    {
        MainPlaying.Instance?.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);

        base.Destroy();
    }

    /// <summary>
    /// 种下（含原地替换）：叠 6 层娇贵
    /// </summary>
    private void OnPlanted(PlantPlantedEventArgs e)
    {
        if (UI == null) return;
        if (e.plant != this) return;

        buffs.Add(BuffType.Delicate, null, DelicateOnPlanted);
    }

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;

        //先按当前娇贵层数算额外金币（成熟本身不清娇贵）
        int extra = buffs.GetStack(BuffType.Delicate);
        int total = coin + extra;

        GainCoin(total);
        UI.SummonCoinNumber(total);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance?.eventAggregator.Publish(ref e);
    }
}
