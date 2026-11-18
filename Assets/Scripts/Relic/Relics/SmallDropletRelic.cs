using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小水滴：绿色品质，价格20，每天开始时获得1滴水
/// </summary>
public class SmallDropletRelic : Relic
{
    public SmallDropletRelic() : base(RelicType.SmallDroplet, "小水滴", 20, Rarity.Green)
    {

    }

    public override string Description => "每天开始时获得2滴水。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        //每天开始时额外获得2滴水
        MainPlaying.Instance.waterCount += 2;
        SummonWaterNumber(2);   //格子中心飘 +2
        MainPlaying.Instance.UpdateUIs();
    }
}
