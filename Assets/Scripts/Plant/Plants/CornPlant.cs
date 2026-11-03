using UnityEngine;
public class CornPlant : Plant
{
    public CornPlant() : base(name: "玉米", PlantType.Corn, growthTime: 2, coin: 2, price: 1, rarity: Rarity.White)
    {

    }
    public override string Description => base.Description;
}
