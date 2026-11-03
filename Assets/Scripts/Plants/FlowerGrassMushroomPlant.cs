using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花草菇果：蓝色品质，价格15，成长值5，金币值8<br/>
/// 同时算作花、草、蘑菇、果四类（全流派）；每天开始时自身成长两次
/// </summary>
public class FlowerGrassMushroomPlant : Plant
{
    /// <summary>
    /// 每天开始时自身成长的次数
    /// </summary>
    private const int GrowTimesPerDay = 2;

    public FlowerGrassMushroomPlant() : base(name: "花草菇果", PlantType.FlowerGrassMushroom, growthTime: 5, coin: 8, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Flower);
        SpecialNames.Add(SpecialName.Grass);
        SpecialNames.Add(SpecialName.Mushroom);
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{Coin}金币。种下后，同时算作花、草、蘑菇、果类；每天开始时自身成长{GrowTimesPerDay}次。";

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
    /// 每天开始时自身成长两次（不算玩家浇水）
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        for (int i = 0; i < GrowTimesPerDay; i++)
        {
            //成长可能引发连锁（成熟、其它遗物/植物连带生长），每轮都要确认自己还活着
            if (UI == null) return;

            WaterOnce(false);
        }

        MainPlaying.Instance.UpdateUIs();
    }
}
