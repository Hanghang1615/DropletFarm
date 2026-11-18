using UnityEngine;

/// <summary>
/// 潮湿蘑菇：绿色品质，价格20，唯一<br/>
/// 蘑菇类植物受玩家浇水时，80% 概率额外生长1次（这次生长不算玩家浇水）
/// </summary>
public class DampMushroomRelic : Relic
{
    /// <summary>
    /// 额外生长一次的概率
    /// </summary>
    private const float ExtraGrowChance = 0.75f;

    public DampMushroomRelic() : base(RelicType.DampMushroom, "潮湿蘑菇", 20, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"蘑菇类植物受玩家浇水时，{ExtraGrowChance * 100f:F0}%概率额外生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlayerWateredPlantEventArgs>(OnPlayerWateredPlant);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlayerWateredPlantEventArgs>(OnPlayerWateredPlant);
    }

    /// <summary>
    /// 玩家浇完水后，若是蘑菇类则再长1次
    /// </summary>
    private void OnPlayerWateredPlant(PlayerWateredPlantEventArgs e)
    {
        Plant plant = e.plant;

        //浇水连锁里植物可能已经死亡（Destroy 会把 UI 置空）
        if (plant == null || plant.UI == null) return;
        if (plant.SpecialNames == null || !plant.SpecialNames.Contains(SpecialName.Mushroom)) return;

        //按概率触发
        if (Random.value >= ExtraGrowChance) return;

        //直接长1次，且不算玩家浇水：
        //1. 不会触发蘑菇自身的「玩家浇水」效果（伞菇浇邻居、丛菇浇其它丛菇）
        //2. 不会再次发布 PlayerWateredPlantEventArgs，天然不会反复触发本遗物
        plant.WaterOnce(WaterSource.None, this);
    }
}
