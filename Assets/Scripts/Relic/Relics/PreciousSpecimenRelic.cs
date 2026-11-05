using UnityEngine;

/// <summary>
/// 珍贵标本：金色品质，价格50，唯一<br/>
/// <b>植物每有 3 层娇贵，其获取金币数 +1</b>（任何植物，不限流派）<br/>
/// <br/>
/// 细节：<br/>
/// - 走 <see cref="BuffType.PreciousSpecimenGain"/>（来源 = 本遗物），层数固定 1，
///   实际加多少金币由当时的娇贵层数现算（5 层 → +1，6 层 → +2）。<br/>
/// - <b>不需要订阅 Buff 增删事件</b>：那两个 Buff 类自己声明了
///   <see cref="Buff.DependsOnOtherBuffs"/>，<see cref="BuffManager"/> 会在宿主 Buff 变动后自动重算。<br/>
/// - 新长出来的植物通过 <see cref="PlantPlantedEventArgs"/> 补挂。
/// </summary>
public class PreciousSpecimenRelic : Relic
{
    public PreciousSpecimenRelic() : base(RelicType.PreciousSpecimen, "珍贵标本", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description =>
        $"植物每有{PreciousSpecimenGainBuff.DelicatePerCoin}层娇贵，获取金币数+1。";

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

        //固定 1 层（层数只用来标识「有这个遗物」，实际金币由娇贵层数现算）
        int have = p.buffs.GetStack(BuffType.PreciousSpecimenGain, this);
        if (have != 1) p.buffs.Add(BuffType.PreciousSpecimenGain, this, 1 - have);
    }
}
