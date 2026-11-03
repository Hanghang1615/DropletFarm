using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GhostSweetBerryPlant : Plant
{
    private int remainDay = 3;

    public GhostSweetBerryPlant() : base(name: "幽灵甜莓", PlantType.GhostSweetBerry, growthTime: 15, coin: 50, price: 30, rarity: Rarity.Golden)
    {
        remainDay = 3;
    }

    public override string Description => $"成熟时获得{Coin}金币。在{remainDay}天后死亡。";

    public override void Summon()
    {
        remainDay = 3;
        //订阅每日开局事件
        MainPlaying.Instance.eventAggregator.Subscribe<BeforeOneDayStartEventArgs>(OnDayStart);
    }

    public override void Destroy()
    {
        base.Destroy();
        MainPlaying.Instance.eventAggregator.Unsubscribe<BeforeOneDayStartEventArgs>(OnDayStart);
    }

    private void OnDayStart(BeforeOneDayStartEventArgs args)
    {
        remainDay--;
        //3天后销毁
        if (remainDay <= 0)
        {
            MainPlaying.Instance.RemovePlant(this);
        }
    }
}