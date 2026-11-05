using UnityEngine;

/// <summary>
/// 混合养料：蓝色品质，价格30，唯一<br/>
/// <b>同时拥有滋养和娇贵的植物，获取金币数 +2</b>（任何植物，不限流派）<br/>
/// <br/>
/// 细节：<br/>
/// - 走 <see cref="BuffType.MixedFertilizerGain"/>（来源 = 本遗物），<b>条件型光环</b>：
///   滋养或娇贵任一归零，加成立刻消失；补齐之后立刻回来。<br/>
/// - <b>不需要订阅 Buff 增删事件</b>：那两个 Buff 类自己声明了
///   <see cref="Buff.DependsOnOtherBuffs"/>，<see cref="BuffManager"/> 会在宿主 Buff 变动后自动重算。<br/>
/// - 新长出来的植物通过 <see cref="PlantPlantedEventArgs"/> 补挂。
/// </summary>
public class MixedFertilizerRelic : Relic
{
    public MixedFertilizerRelic() : base(RelicType.MixedFertilizer, "混合养料", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"同时拥有滋养和娇贵的植物获取金币数+{MixedFertilizerGainBuff.CoinPerLayer}。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlanted);

        ForEachLivingPlant(Apply);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);

        //卖掉遗物：撤销本遗物施加的加成
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    private void OnPlanted(PlantPlantedEventArgs e)
    {
        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        Apply(p);
    }

    private void Apply(Plant p)
    {
        if (p == null || p.UI == null) return;

        //1 层 = 条件满足时 +2 金币；重复添加同一来源只会累加层数，所以这里保证正好 1 层
        int have = p.buffs.GetStack(BuffType.MixedFertilizerGain, this);
        if (have != 1) p.buffs.Add(BuffType.MixedFertilizerGain, this, 1 - have);
    }
}
