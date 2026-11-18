using UnityEngine;

/// <summary>
/// 花蜜罐：绿色品质，价格20，唯一<br/>
/// 花类植物成熟时，25% 概率获得 1 滴水
/// </summary>
public class NectarJarRelic : Relic
{
    /// <summary>
    /// 触发概率
    /// </summary>
    private const float TriggerChance = 0.25f;

    /// <summary>
    /// 触发一次获得的水量
    /// </summary>
    private const int WaterGain = 1;

    public NectarJarRelic() : base(RelicType.NectarJar, "花蜜罐", 20, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"花类植物成熟时，{TriggerChance * 100f:F0}%概率获得{WaterGain}滴水。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnFlowerMaturing);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnFlowerMaturing);
    }

    private void OnFlowerMaturing(PlantMaturingEventArgs e)
    {
        Plant plant = e.plant;

        //成熟连锁里植物可能已经死了（Destroy 会把 UI 置空）
        if (plant == null || plant.UI == null) return;
        if (plant.SpecialNames == null || !plant.SpecialNames.Contains(SpecialName.Flower)) return;

        if (Random.value >= TriggerChance) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        mp.waterCount += WaterGain;
        SummonWaterNumber(WaterGain);

        //成熟常发生在生长连锁中途（plants 数据未稳定），只刷水滴文本
        mp.RefreshWaterUI();
    }
}
