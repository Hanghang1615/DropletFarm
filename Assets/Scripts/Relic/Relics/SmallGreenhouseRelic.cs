using UnityEngine;

/// <summary>
/// 小型温室：绿色品质，价格15，唯一<br/>
/// <b>每天开始时，场上所有兰类植物获得 1 层滋养</b><br/>
/// <br/>
/// 细节：<br/>
/// - 挂 <see cref="AfterOneDayStartEventArgs"/>：当天就能在面板上看到这一层，
///   但要<b>次日清晨</b>才会被 <see cref="NutrientBuff"/> 兑现成成长。<br/>
/// - 加成走 <see cref="BuffType.Nutrient"/>（来源 = 本遗物），卖遗物时精确撤销<br/>
///   （已经在当天兑掉的层数不会因此回退，那是既成事实）。
/// </summary>
public class SmallGreenhouseRelic : Relic
{
    /// <summary>每天开始时给几层滋养</summary>
    private const int NutrientLayers = 1;

    public SmallGreenhouseRelic() : base(RelicType.SmallGreenhouse, "小型温室", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"每天开始时，所有兰类植物获得{NutrientLayers}层滋养。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);

        //卖掉遗物：把还没兑现的滋养撤掉
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        ForEachLivingPlant(p =>
        {
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Orchid)) return;

            p.buffs.Add(BuffType.Nutrient, this, NutrientLayers);
        });
    }
}
