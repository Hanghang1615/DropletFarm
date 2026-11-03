using System.Collections.Generic;

public class TrumpetFlowerPlant : Plant
{
    public TrumpetFlowerPlant() : base(name: "喇叭花", PlantType.TrumpetFlower, growthTime: 2, coin: 3, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{Coin}金币，每次成熟都使周围8格所有花类植物下一次成熟时的金币收益+1（可叠加）。";

    public override void Maturing()
    {
        base.Maturing();
        List<Plant> neighbors8 = Get8Neighbors();
        foreach (var p in neighbors8)
        {
            //连锁中途可能已经有植物被 Destroy（UI 置空但还留在网格里）
            if (p == null || p.UI == null) continue;

            if (p.SpecialNames.Contains(SpecialName.Flower))
            {
                p.tempCoinBonus += 1;
                p.UI.UpdateInfos();
            }
        }
    }
}