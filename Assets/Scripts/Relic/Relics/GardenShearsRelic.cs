using UnityEngine;

/// <summary>
/// 园艺剪：金色品质，价格50，唯一<br/>
/// <b>植物被滋养浇水时，<see cref="TriggerChance"/> 概率获得 1 层娇贵</b>（任何植物，不限流派）<br/>
/// <br/>
/// 细节：<br/>
/// - 「滋养浇水」= <see cref="WaterSource.isNutrientWater"/>，也就是
///   <see cref="NutrientBuff"/> 在每天开始时把存着的层数逐层兑现时打的那几次水。<br/>
/// - 于是一个「滋养越多 → 娇贵越多」的正反馈：给非兰类植物挂娇贵，配合
///   「黄蝉兰」「珍贵标本」「混合养料」能转化成真金白银。<br/>
/// - 来源传 <c>null</c>（和滋养一样）：娇贵是挂在植物身上的状态，卖掉遗物不回退。
/// </summary>
public class GardenShearsRelic : Relic
{
    /// <summary>触发概率</summary>
    private const float TriggerChance = 0.2f;

    /// <summary>触发一次给几层娇贵</summary>
    private const int DelicateLayers = 1;

    public GardenShearsRelic() : base(RelicType.GardenShears, "园艺剪", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description =>
        $"植物被滋养浇水时，{TriggerChance * 100f:F0}%概率获得{DelicateLayers}层娇贵。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantGrewEventArgs>(OnPlantGrew);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantGrewEventArgs>(OnPlantGrew);
    }

    private void OnPlantGrew(PlantGrewEventArgs e)
    {
        //只认滋养浇水
        if (!e.water.isNutrientWater) return;

        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        if (Random.value >= TriggerChance) return;

        p.buffs.Add(BuffType.Delicate, null, DelicateLayers);
    }
}
