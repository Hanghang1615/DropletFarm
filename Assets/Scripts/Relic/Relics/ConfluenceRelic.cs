using UnityEngine;

/// <summary>
/// 汇流：金色品质，价格50，唯一<br/>
/// 场上植物生长时，若是<b>蘑菇浇水</b>，则有20%概率不生长，改为获得1滴水
/// </summary>
public class ConfluenceRelic : Relic
{
    /// <summary>
    /// 把一次「蘑菇浇水的生长」变成 1 滴水的概率
    /// </summary>
    private const float RedirectChance = 0.20f;

    /// <summary>
    /// 每次改道获得的水滴数
    /// </summary>
    private const int WaterPerRedirect = 1;

    public ConfluenceRelic() : base(RelicType.Confluence, "汇流", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"场上植物生长时，若是蘑菇浇水，则有{RedirectChance * 100f:F0}%概率不生长，改为获得{WaterPerRedirect}滴水。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantWateredEventArgs>(OnPlantWatered);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantWateredEventArgs>(OnPlantWatered);
    }

    /// <summary>
    /// 生长前否决钩子：蘑菇浇水的生长有概率被换成 1 滴水
    /// </summary>
    private void OnPlantWatered(PlantWateredEventArgs e)
    {
        //只要蘑菇浇水
        if (!e.water.isMushroomWater) return;

        //已经被别的效果否决了（将来若有其它遗物），不再重复结算
        if (!e.CanWater) return;

        if (Random.value >= RedirectChance) return;

        //否决这次生长，植物不会 water++、不会飘字、也不会判定成熟
        e.CanWater = false;

        var mp = MainPlaying.Instance;
        mp.waterCount += WaterPerRedirect;
        SummonWaterNumber(WaterPerRedirect);   //格子左侧飘水

        //生长发生在浇水连锁中途，plants 数据未必稳定，只刷水滴文本
        mp.RefreshWaterUI();
    }
}
