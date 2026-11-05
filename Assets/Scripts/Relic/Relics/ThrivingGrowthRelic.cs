using UnityEngine;

/// <summary>
/// 茁壮成长：绿色品质，价格15，唯一<br/>
/// <b>场上出现一株草类植物时，80% 概率其获取金币数 +1</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「出现」= <see cref="PlantPlantedEventArgs"/>，覆盖：新买种下、灾难变形、神秘草变草、野草繁殖、孕生草繁殖等，
///   与「孕生草」「异果授粉」口径一致。<br/>
/// - **每次出现都独立掷一次 80%**（同一株被变形/替换后再次出现也会再掷）。<br/>
/// - 杂草带草标签，也算草类；「我全都要」给中心四格补的标签同样生效。<br/>
/// - 加成走 <see cref="BuffType.ThrivingGrowthGain"/>（来源 = 本遗物），卖遗物会回退。
/// </summary>
public class ThrivingGrowthRelic : Relic
{
    /// <summary>触发概率（0~1）</summary>
    private const float TriggerChance = 0.8f;

    /// <summary>触发时增加的金币</summary>
    private const int CoinBonus = 1;

    public ThrivingGrowthRelic() : base(RelicType.ThrivingGrowth, "茁壮成长", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"场上出现一株草类植物时，{Mathf.RoundToInt(TriggerChance * 100)}%概率其获取金币数+{CoinBonus}。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant planted = e.plant;
        if (planted == null || planted.UI == null) return;

        //必须是草类
        if (planted.SpecialNames == null || !planted.SpecialNames.Contains(SpecialName.Grass)) return;

        if (Random.value >= TriggerChance) return;

        //走 Buff（来源 = 本遗物）：卖出遗物时会自动撤销
        planted.buffs.Add(BuffType.ThrivingGrowthGain, this, CoinBonus);
    }
}
