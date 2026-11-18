using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 遗物工厂：和 PlantFactory 一样，负责按类型生成遗物、随机抽遗物
/// </summary>
public class RelicFactory
{
    public static RelicFactory Instance { get; } = new RelicFactory();

    private RelicFactory()
    {

    }

    /// <summary>
    /// 根据类型创建遗物实例<br/>
    /// <br/>
    /// 【排序约定】按「稀有度 绿 → 蓝 → 金」分组，组内按「非唯一 → 唯一」排列，
    /// 便于维护时快速定位。行内注释格式：<c>// 名字 稀有度 价格 [唯一]</c>。
    /// </summary>
    public Relic GetRelic(RelicType type)
    {
        return type switch
        {
            // ================= 绿色品质 =================
            RelicType.SmallDroplet => new SmallDropletRelic(),                // 小水滴     绿 20
            RelicType.BotanicalGarden => new BotanicalGardenRelic(),          // 植物园     绿 15
            RelicType.SpaceUtilization => new SpaceUtilizationRelic(),        // 空间利用   绿 10
            RelicType.GrassRecycling => new GrassRecyclingRelic(),            // 小草回收站 绿 15 唯一
            RelicType.Humus => new HumusRelic(),                              // 腐殖土     绿 15 唯一
            RelicType.FlowerDew => new FlowerDewRelic(),                      // 花露       绿 15
            RelicType.RipeFruitAroma => new RipeFruitAromaRelic(),            // 熟果香     绿 15 唯一
            RelicType.CoinMagnet => new CoinMagnetRelic(),                    // 吸金磁     绿 15
            RelicType.LittleBee => new LittleBeeRelic(),                      // 小蜜蜂     绿 15 唯一
            RelicType.ThrivingGrowth => new ThrivingGrowthRelic(),            // 茁壮成长   绿 15 唯一
            RelicType.GiantFruit => new GiantFruitRelic(),                    // 巨大果实   绿 15
            RelicType.SmallCopperCoin => new SmallCopperCoinRelic(),          // 小铜币     绿 15 唯一
            RelicType.IceCream => new IceCreamRelic(),                        // 冰淇淋     绿 15 唯一
            RelicType.WateringCan => new WateringCanRelic(),                  // 洒水壶     绿 15（回收只给6水）
            RelicType.CrossPollination => new CrossPollinationRelic(),        // 异果授粉   绿 15 唯一
            RelicType.DampMushroom => new DampMushroomRelic(),                // 潮湿蘑菇   绿 20 唯一
            RelicType.MyceliumMat => new MyceliumMatRelic(),                  // 菌毯       绿 15 唯一
            RelicType.NectarJar => new NectarJarRelic(),                      // 花蜜罐     绿 20 唯一
            RelicType.OrchidSoil => new OrchidSoilRelic(),                    // 兰花土     绿 15 唯一
            RelicType.DelicateRebate => new DelicateRebateRelic(),            // 娇贵返利   绿 15 唯一
            RelicType.SmallGreenhouse => new SmallGreenhouseRelic(),          // 小型温室   绿 15 唯一

            // ================= 蓝色品质 =================
            RelicType.GoldenGrass => new GoldenGrassRelic(),                  // 黄金草     蓝 30
            RelicType.GrowthFund => new GrowthFundRelic(),                    // 成长基金   蓝 35
            RelicType.FlowerObsession => new FlowerObsessionRelic(),          // 花之痴迷   蓝 40 唯一
            RelicType.FreeRefresh => new FreeRefreshRelic(),                  // 免费刷新   蓝 30 唯一
            RelicType.MushroomPotential => new MushroomPotentialRelic(),      // 蘑菇潜力   蓝 30 唯一
            RelicType.ArtificialRain => new ArtificialRainRelic(),            // 人工降雨   蓝 35
            RelicType.FlowerSea => new FlowerSeaRelic(),                      // 花海       蓝 35 唯一
            RelicType.SuperiorFruit => new SuperiorFruitRelic(),              // 优良果实   蓝 30 唯一
            RelicType.Pheromone => new PheromoneRelic(),                      // 信息素     蓝 30 唯一
            RelicType.HarvestHourglass => new HarvestHourglassRelic(),        // 丰收沙漏   蓝 35 唯一
            RelicType.OldLedger => new OldLedgerRelic(),                      // 旧账本     蓝 35 唯一
            RelicType.Radiation => new RadiationRelic(),                      // 辐射       蓝 30 唯一
            RelicType.MixedFertilizer => new MixedFertilizerRelic(),          // 混合养料   蓝 30 唯一
            RelicType.WaterAbsorbingRoot => new WaterAbsorbingRootRelic(),    // 吸水草根   蓝 30 唯一
            RelicType.WetClock => new WetClockRelic(),                        // 湿润时钟   蓝 30 唯一
            RelicType.ExplosiveSeed => new ExplosiveSeedRelic(),              // 爆炸种子   蓝 35 唯一（草）
            RelicType.PollenSpread => new PollenSpreadRelic(),                // 花粉传播   蓝 30 唯一（花）
            RelicType.MushroomRing => new MushroomRingRelic(),                // 蘑菇年轮   蓝 35 唯一（菇）
            RelicType.StrangeFruit => new StrangeFruitRelic(),                // 奇异果     蓝 35 唯一（果）
            RelicType.NutrientJar => new NutrientJarRelic(),                  // 养料罐     蓝 30（兰）

            // ================= 金色品质 =================
            RelicType.GlowingFruit => new GlowingFruitRelic(),                // 发光果     金 50
            RelicType.InfiniteWater => new InfiniteWaterRelic(),              // 无限水     金 50 唯一
            RelicType.HappyFlower => new HappyFlowerRelic(),                  // 开心小花   金 50 唯一
            RelicType.Confluence => new ConfluenceRelic(),                    // 汇流       金 50 唯一
            RelicType.Backpack => new BackpackRelic(),                        // 背包       金 50 唯一
            RelicType.FruitBasket => new FruitBasketRelic(),                  // 果篮       金 50 唯一
            RelicType.EnokiMushroom => new EnokiMushroomRelic(),              // 金针菇     金 50 唯一
            RelicType.WantItAll => new WantItAllRelic(),                      // 我全都要   金 50 唯一
            RelicType.SuperFlowerFertilizer => new SuperFlowerFertilizerRelic(), // 超级花肥 金 50 唯一
            RelicType.DeathCertificate => new DeathCertificateRelic(),        // 死亡证明   金 50 唯一
            RelicType.Shower => new ShowerRelic(),                            // 阵雨       金 50
            RelicType.MysteryGold => new MysteryGoldRelic(),                  // 神秘金     金 50（回收变金色植物）
            RelicType.GardenShears => new GardenShearsRelic(),                // 园艺剪     金 50 唯一
            RelicType.PreciousSpecimen => new PreciousSpecimenRelic(),        // 珍贵标本   金 50 唯一
            RelicType.BirthCertificate => new BirthCertificateRelic(),        // 出生证明   金 50 唯一

            _ => new SmallDropletRelic(),
        };
    }

    /// <summary>
    /// 随机获取一个遗物
    /// 稀有度权重：Green 57%，Blue 36%，Golden 7%
    /// </summary>
    /// <param name="excludeTypes">要排除的遗物类型（已拥有的唯一遗物）</param>
    public Relic GetRandomRelic(ICollection<RelicType> excludeTypes = null)
    {
        List<RelicType> allTypes = System.Enum.GetValues(typeof(RelicType))
            .Cast<RelicType>()
            .Where(ContentFilter.Allows)
            .ToList();

        if (excludeTypes != null)
        {
            allTypes = allTypes.Where(t => !excludeTypes.Contains(t)).ToList();
        }

        //全被排除了（唯一遗物已集齐），退化为「本局流派内的全部」
        if (allTypes.Count == 0)
        {
            allTypes = System.Enum.GetValues(typeof(RelicType))
                .Cast<RelicType>()
                .Where(ContentFilter.Allows)
                .ToList();
        }

        //按稀有度分组
        Dictionary<Rarity, List<RelicType>> poolByRarity = new()
        {
            { Rarity.White, new List<RelicType>() },
            { Rarity.Green, new List<RelicType>() },
            { Rarity.Blue, new List<RelicType>() },
            { Rarity.Golden, new List<RelicType>() }
        };

        foreach (var t in allTypes)
        {
            poolByRarity[GetRelic(t).rarity].Add(t);
        }

        //权重配置（默认 57:36:7，噩梦模式改为 70:25:5）
        GameSettings.GetRarityWeights(out float greenWeight, out float blueWeight, out float goldenWeight);
        var weightTable = new List<(Rarity rarity, float weight)>()
        {
            (Rarity.Green, greenWeight),
            (Rarity.Blue, blueWeight),
            (Rarity.Golden, goldenWeight)
        };

        //可能摇到空稀有度，最多试几次，防止死循环
        for (int i = 0; i < 20; i++)
        {
            Rarity pickRarity = RandomSelectRarity(weightTable);
            List<RelicType> pool = poolByRarity[pickRarity];
            if (pool.Count == 0) continue;

            return GetRelic(pool[Random.Range(0, pool.Count)]);
        }

        //兜底：从可选遗物里随机一个
        return GetRelic(allTypes[Random.Range(0, allTypes.Count)]);
    }

    /// <summary>
    /// 根据权重随机选择稀有度
    /// </summary>
    private Rarity RandomSelectRarity(List<(Rarity rarity, float weight)> weightList)
    {
        float totalWeight = weightList.Sum(w => w.weight);
        float roll = Random.Range(0f, totalWeight);
        float current = 0f;

        foreach (var (rarity, weight) in weightList)
        {
            current += weight;
            if (roll <= current)
            {
                return rarity;
            }
        }

        return Rarity.Green;
    }
}
