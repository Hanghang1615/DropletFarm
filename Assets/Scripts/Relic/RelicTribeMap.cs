/// <summary>
/// <see cref="RelicType"/> → <see cref="Tribe"/> 的唯一映射表<br/>
/// <br/>
/// <b>为什么集中在一处，而不是每个遗物在构造函数里传</b>：<br/>
/// · 流派是遗物的固有身份，一个遗物只有一个流派，没有「运行时变化」的可能；<br/>
/// · 一个 switch 就能全部看完，加新遗物时忘了填会立刻在 <see cref="Of"/> 里看出来；<br/>
/// · 不用改 43 个遗物子类的构造函数。
/// </summary>
public static class RelicTribeMap
{
    /// <summary>取某个遗物类型的流派（未收录的一律当成 <see cref="Tribe.None"/>）</summary>
    public static Tribe Of(RelicType type)
    {
        switch (type)
        {
            // ================= 无类型（任何阵容都能用） =================
            case RelicType.SmallDroplet: return Tribe.None;
            case RelicType.InfiniteWater: return Tribe.None;
            case RelicType.Backpack: return Tribe.None;
            case RelicType.FreeRefresh: return Tribe.None;
            case RelicType.BotanicalGarden: return Tribe.None;
            case RelicType.SpaceUtilization: return Tribe.None;
            case RelicType.WantItAll: return Tribe.None;
            case RelicType.ArtificialRain: return Tribe.None;
            case RelicType.SmallCopperCoin: return Tribe.None;
            case RelicType.WateringCan: return Tribe.None;
            case RelicType.IceCream: return Tribe.None;
            case RelicType.HarvestHourglass: return Tribe.None;
            case RelicType.OldLedger: return Tribe.None;
            case RelicType.Shower: return Tribe.None;
            case RelicType.MysteryGold: return Tribe.None;
            case RelicType.WetClock: return Tribe.None;

            // ================= 草类 =================
            case RelicType.GoldenGrass: return Tribe.Grass;
            case RelicType.GrassRecycling: return Tribe.Grass;
            case RelicType.WaterAbsorbingRoot: return Tribe.Grass;
            case RelicType.Humus: return Tribe.Grass;
            case RelicType.ThrivingGrowth: return Tribe.Grass;
            case RelicType.BirthCertificate: return Tribe.Grass;
            case RelicType.DeathCertificate: return Tribe.Grass;
            case RelicType.ExplosiveSeed: return Tribe.Grass;

            // ================= 花类 =================
            case RelicType.HappyFlower: return Tribe.Flower;
            case RelicType.FlowerObsession: return Tribe.Flower;
            case RelicType.FlowerDew: return Tribe.Flower;
            case RelicType.NectarJar: return Tribe.Flower;
            case RelicType.FlowerSea: return Tribe.Flower;
            case RelicType.PollenSpread: return Tribe.Flower;
            case RelicType.SuperFlowerFertilizer: return Tribe.Flower;
            case RelicType.LittleBee: return Tribe.Flower;

            // ================= 蘑菇类 =================
            case RelicType.GrowthFund: return Tribe.Mushroom;
            case RelicType.Confluence: return Tribe.Mushroom;
            case RelicType.DampMushroom: return Tribe.Mushroom;
            case RelicType.MyceliumMat: return Tribe.Mushroom;
            case RelicType.EnokiMushroom: return Tribe.Mushroom;
            case RelicType.CoinMagnet: return Tribe.Mushroom;
            case RelicType.MushroomPotential: return Tribe.Mushroom;
            case RelicType.MushroomRing: return Tribe.Mushroom;

            // ================= 果类 =================
            case RelicType.RipeFruitAroma: return Tribe.Fruit;
            case RelicType.CrossPollination: return Tribe.Fruit;
            case RelicType.FruitBasket: return Tribe.Fruit;
            case RelicType.GlowingFruit: return Tribe.Fruit;
            case RelicType.SuperiorFruit: return Tribe.Fruit;
            case RelicType.Pheromone: return Tribe.Fruit;
            case RelicType.GiantFruit: return Tribe.Fruit;
            case RelicType.StrangeFruit: return Tribe.Fruit;

            // ================= 兰类 =================
            case RelicType.OrchidSoil: return Tribe.Orchid;
            case RelicType.Radiation: return Tribe.Orchid;
            case RelicType.DelicateRebate: return Tribe.Orchid;
            case RelicType.SmallGreenhouse: return Tribe.Orchid;
            case RelicType.MixedFertilizer: return Tribe.Orchid;
            case RelicType.GardenShears: return Tribe.Orchid;
            case RelicType.PreciousSpecimen: return Tribe.Orchid;
            case RelicType.NutrientJar: return Tribe.Orchid;

            default: return Tribe.None;
        }
    }
}
