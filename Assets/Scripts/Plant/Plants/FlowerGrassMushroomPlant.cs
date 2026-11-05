using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 融合植物：蓝色品质，价格15，成长值5，金币值8<br/>
/// <b>被视为所有类型</b>（自动带上全部流派标签，加新流派时不用改这里）；每天开始时自身成长两次<br/>
/// （<see cref="PlantType"/> 枚举名保持 <c>FlowerGrassMushroom</c> 不变，避免全项目改名）
/// </summary>
public class FlowerGrassMushroomPlant : Plant
{
    /// <summary>
    /// 每天开始时自身成长的次数
    /// </summary>
    private const int GrowTimesPerDay = 2;

    public FlowerGrassMushroomPlant() : base(name: "融合植物", PlantType.FlowerGrassMushroom, growthTime: 5, coin: 8, price: 15, rarity: Rarity.Blue)
    {
        //全部流派标签（含未解锁的流派）：以后加新流派这里自动跟上
        foreach (SpecialName n in Tribes.AllSpecialNames) SpecialNames.Add(n);
    }

    public override string Description => $"成熟时获得{coin}金币，被视为所有类型；每天开始时自身成长{GrowTimesPerDay}次。";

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

            WaterOnce(WaterSource.Mushroom);
        }

        MainPlaying.Instance.UpdateUIs();
    }
}
