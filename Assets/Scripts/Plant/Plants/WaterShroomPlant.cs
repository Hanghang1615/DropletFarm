using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaterShroomPlant : Plant
{
    // 标记今天是否已经触发过成熟触发洒水，一天仅第一次成熟生效
    private bool _todayHasMatureTrigger;

    public WaterShroomPlant() : base(name: "洒水菇", PlantType.WaterShroom, growthTime: 2, coin: 2, price: 4, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Mushroom);
    }

    public override string Description => $"成熟时获得{coin}金币。每天开始时和每天第一次成熟时，周围8格植物生长1次。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<BeforeOneDayStartEventArgs>(OnDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<BeforeOneDayStartEventArgs>(OnDayStart);
        base.Destroy();
    }

    private void OnDayStart(BeforeOneDayStartEventArgs args)
    {
        // 新一天，重置成熟触发标记
        _todayHasMatureTrigger = false;

        // 每日开局洒水
        List<Plant> neighbors = Get8Neighbors();
        foreach (Plant p in neighbors)
        {
            p.WaterOnce(WaterSource.Mushroom, this);
        }
        MainPlaying.Instance.UpdateUIs();
    }

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new PlantMaturingEventArgs() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        // 仅今天第一次成熟才触发洒水
        if (!_todayHasMatureTrigger)
        {
            _todayHasMatureTrigger = true;
            List<Plant> neighbors = Get8Neighbors();
            foreach (Plant p in neighbors)
            {
                p.WaterOnce(WaterSource.Mushroom, this);
            }
            MainPlaying.Instance.UpdateUIs();
        }
    }
}
