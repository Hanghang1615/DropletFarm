using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeedsPlant : Plant
{
    public WeedsPlant() : base(name: "杂草", PlantType.Weeds, growthTime: 3, coin: 1, price: 1, rarity: Rarity.White)
    {
        SpecialNames.Add(SpecialName.Grass);
    }
    public override string Description => base.Description;
}
