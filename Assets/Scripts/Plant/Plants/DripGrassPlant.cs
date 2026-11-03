using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DripGrassPlant : Plant
{
    public DripGrassPlant() : base(name: "滴水草", PlantType.DripGrass, growthTime: 4, coin: 3, price: 5)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{Coin}金币，并获得1滴水。";

    public override void Maturing()
    {
        base.Maturing();
        //成熟额外增加1滴水
        MainPlaying.Instance.waterCount += 1;
        MainPlaying.Instance.UpdateUIs();
    }
}