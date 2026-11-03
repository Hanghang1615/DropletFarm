using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蓄水菇：蘑菇类，绿色品质，价格8，成长值5，金币值4<br/>
/// 每天开始时，获得等同于自身当前含水量的水滴，随后自身含水量减半
/// </summary>
public class WaterStorageShroomPlant : Plant
{
    public WaterStorageShroomPlant() : base(name: "蓄水菇", PlantType.WaterStorageShroom, growthTime: 5, coin: 4, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{Coin}金币。每天开始时，获得等同于自身当前含水量的水滴，随后自身含水量减半。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        base.Destroy();
    }

    /// <summary>
    /// 每天开始：把自身含水量换成玩家的水，然后自身含水量减半
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        //连锁里可能已经被铲掉了（Destroy 会把 UI 置空）
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        int gain = water;
        if (gain > 0)
        {
            mp.waterCount += gain;
            UI.SummonWaterNumber(gain);
        }

        //含水量减半（向下取整）
        water /= 2;

        UI.UpdateInfos();
        mp.UpdateUIs();
    }
}
