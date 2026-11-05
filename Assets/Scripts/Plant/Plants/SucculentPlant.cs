using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SucculentPlant : Plant
{
    public SucculentPlant() : base(name: "小多肉", PlantType.Succulent, growthTime: 3, coin: 3, price: 6)
    {

    }

    public override string Description => $"成熟时获得{coin}金币。上下左右4格植物成熟时，自身生长1次。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnNeighborPlantMature);
    }

    public override void Destroy()
    {
        base.Destroy();
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnNeighborPlantMature);
    }

    private void OnNeighborPlantMature(PlantMaturingEventArgs args)
    {
        if (this == null || args.plant == null) return;
        Plant triggerPlant = args.plant;
        if (triggerPlant == this) return;

        List<Plant> myNeighbors = Get4Neighbors();
        if (myNeighbors.Contains(triggerPlant))
        {
            //报告归属：让多肉长的是「刚成熟的那株」，不是自己
            MainPlaying.Instance.EnqueueWaterPlant(this, WaterSource.None, triggerPlant);
        }
    }
}