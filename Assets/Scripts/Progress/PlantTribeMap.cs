/// <summary>
/// <see cref="PlantType"/> → <see cref="Tribe"/> 的唯一映射表<br/>
/// <br/>
/// <b>为什么不能用 <see cref="Plant.SpecialNames"/> 判断</b>：
/// 那是运行时可变的标签集合（「我全都要」「花之痴迷」会往里加），
/// 而流派筛选要的是植物的<b>固有身份</b>，必须在生成阶段就是确定值。<br/>
/// <br/>
/// <b>白色植物</b>：它们不进商店池（开局赠送 / 灾难生成），流派只是登记一下，不影响筛选。<br/>
/// <b>无流派植物</b>：归于 <see cref="Tribe.None"/>，永远可选。
/// </summary>
public static class PlantTribeMap
{
    /// <summary>取某个植物的流派（未收录的一律当成 <see cref="Tribe.None"/>）</summary>
    public static Tribe Of(PlantType type)
    {
        switch (type)
        {
            // ================= 白色品质 =================
            case PlantType.Corn: return Tribe.None;               // 玉米（开局赠送）
            case PlantType.Weeds: return Tribe.Grass;             // 杂草（开局赠送 / 杂草丛生）
            case PlantType.SporeMushroom: return Tribe.Mushroom;  // 孢子（寄生孢子）
            case PlantType.Dodder: return Tribe.None;             // 菟丝子（争抢）
            case PlantType.CoinDevourVine: return Tribe.None;     // 吞金蔓（夺舍）
            case PlantType.PlasticPlant: return Tribe.None;       // 塑料植物（塑料化）
            case PlantType.GhostGrass: return Tribe.Grass;          // 幽灵草（小草回收站，带草标签）

            // ================= 无流派 =================
            case PlantType.Onion: return Tribe.None;
            case PlantType.Succulent: return Tribe.None;
            case PlantType.LeafUmbrella: return Tribe.None;
            case PlantType.Watermelon: return Tribe.None;
            case PlantType.FlowerGrassMushroom: return Tribe.None;  // 融合植物（被视为所有类型）
            case PlantType.GhostSweetBerry: return Tribe.None;
            case PlantType.GoldenLotus: return Tribe.None;

            // ================= 蘑菇类 =================
            case PlantType.ClusterShroom: return Tribe.Mushroom;
            case PlantType.PuffShroom: return Tribe.Mushroom;
            case PlantType.WaterShroom: return Tribe.Mushroom;
            case PlantType.WaterStorageShroom: return Tribe.Mushroom;
            case PlantType.CrossShroom: return Tribe.Mushroom;
            case PlantType.FumeShroom: return Tribe.Mushroom;
            case PlantType.MagicMushroom: return Tribe.Mushroom;
            case PlantType.MushroomMother: return Tribe.Mushroom;
            case PlantType.UmbrellaMushroom: return Tribe.Mushroom;
            case PlantType.RainShroom: return Tribe.Mushroom;

            // ================= 花类 =================
            case PlantType.StepFlower: return Tribe.Flower;
            case PlantType.ShatteredGoldFlower: return Tribe.Flower;
            case PlantType.Lotus: return Tribe.Flower;
            case PlantType.Moonbloom: return Tribe.Flower;
            case PlantType.StinkFlower: return Tribe.Flower;
            case PlantType.TrumpetFlower: return Tribe.Flower;
            case PlantType.Epiphyllum: return Tribe.Flower;
            case PlantType.SpiderLily: return Tribe.Flower;
            case PlantType.FlameFlower: return Tribe.Flower;
            case PlantType.Honeysuckle: return Tribe.Flower;

            // ================= 草类 =================
            case PlantType.DripGrass: return Tribe.Grass;
            case PlantType.MysteriousGrass: return Tribe.Grass;
            case PlantType.WildGrass: return Tribe.Grass;
            case PlantType.FoxtailGrass: return Tribe.Grass;
            case PlantType.Tumbleweed: return Tribe.Grass;
            case PlantType.TallGrass: return Tribe.Grass;
            case PlantType.PregnancyGrass: return Tribe.Grass;
            case PlantType.HayBale: return Tribe.Grass;
            case PlantType.DeathGrass: return Tribe.Grass;
            case PlantType.SoulGrass: return Tribe.Grass;

            // ================= 果类 =================
            case PlantType.CatalystFruit: return Tribe.Fruit;
            case PlantType.SugarHeartFruit: return Tribe.Fruit;
            case PlantType.MilkFruit: return Tribe.Fruit;
            case PlantType.ColumnFruit: return Tribe.Fruit;
            case PlantType.SandFruit: return Tribe.Fruit;
            case PlantType.GoldenFruit: return Tribe.Fruit;
            case PlantType.StarFruit: return Tribe.Fruit;
            case PlantType.GinsengFruit: return Tribe.Fruit;
            case PlantType.EggYolkFruit: return Tribe.Fruit;
            case PlantType.DragonPalaceFruit: return Tribe.Fruit;

            // ================= 兰类 =================
            case PlantType.SpringOrchid: return Tribe.Orchid;
            case PlantType.SlipperOrchid: return Tribe.Orchid;
            case PlantType.NewYearOrchid: return Tribe.Orchid;
            case PlantType.RabbitEarOrchid: return Tribe.Orchid;
            case PlantType.LongLeafOrchid: return Tribe.Orchid;
            case PlantType.BulbOrchid: return Tribe.Orchid;
            case PlantType.ColdOrchid: return Tribe.Orchid;
            case PlantType.HoodedOrchid: return Tribe.Orchid;
            case PlantType.YellowCicadaOrchid: return Tribe.Orchid;
            case PlantType.TigerHeadOrchid: return Tribe.Orchid;

            default: return Tribe.None;
        }
    }
}
