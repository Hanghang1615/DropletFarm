using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlantFactory
{
    public static PlantFactory Instance { get; } = new PlantFactory();

    private PlantFactory()
    {

    }

    /// <summary>
    /// 根据类型创建植物实例<br/>
    /// <br/>
    /// 【排序约定】按「流派分组 → 组内稀有度」排列，方便维护时快速定位：<br/>
    /// 1. 白色品质（无色）：玉米、杂草、孢子<br/>
    /// 2. 无流派的（含只有它有的「全流派」花草菇果）<br/>
    /// 3. 蘑菇类<br/>
    /// 4. 花类<br/>
    /// 5. 草类<br/>
    /// 6. 果类<br/>
    /// 7. 兰类<br/>
    /// 每组内部按 绿 → 蓝 → 金 排列。新增植物时请插到对应组的对应稀有度位置。
    /// </summary>
    public Plant GetPlant(PlantType type)
    {
        return type switch
        {
            // ================= 白色品质（无色） =================
            PlantType.Corn => new CornPlant(),                        // 玉米     白
            PlantType.Weeds => new WeedsPlant(),                      // 杂草     白（草类）
            PlantType.SporeMushroom => new SporeMushroomPlant(),      // 孢子     白（蘑菇类）
            // 下面三个是「干扰性」白色植物：无流派、售价 1。白色不在商店权重表里，抽不到
            PlantType.Dodder => new DodderPlant(),                    // 菟丝子   白
            PlantType.CoinDevourVine => new CoinDevourVinePlant(),    // 吞金蔓   白
            PlantType.PlasticPlant => new PlasticPlant(),             // 塑料植物 白
            PlantType.GhostGrass => new GhostGrassPlant(),                // 幽灵草   白（小草回收站产物）

            // ================= 无流派的 =================
            // 花草菇果同时具备花/草/蘑菇/果四个标签，不属于单一流派，因此放在本组
            PlantType.Onion => new OnionPlant(),                      // 洋葱     绿
            PlantType.Succulent => new SucculentPlant(),              // 小多肉   绿
            PlantType.LeafUmbrella => new LeafUmbrellaPlant(),        // 叶子伞   绿
            PlantType.Watermelon => new WatermelonPlant(),            // 西瓜     蓝
            PlantType.FlowerGrassMushroom => new FlowerGrassMushroomPlant(), // 花草菇果 蓝（全流派）
            PlantType.GhostSweetBerry => new GhostSweetBerryPlant(),  // 幽灵甜莓 金
            PlantType.GoldenLotus => new GoldenLotusPlant(),          // 盼金莲   金

            // ================= 蘑菇类 =================
            PlantType.ClusterShroom => new ClusterShroomPlant(),      // 丛菇     绿
            PlantType.PuffShroom => new PuffShroomPlant(),            // 小喷菇   绿
            PlantType.WaterShroom => new WaterShroomPlant(),          // 洒水菇   绿
            PlantType.WaterStorageShroom => new WaterStorageShroomPlant(), // 蓄水菇 绿
            PlantType.CrossShroom => new CrossShroomPlant(),          // 十字菇   绿
            PlantType.FumeShroom => new FumeShroomPlant(),            // 大喷菇   蓝
            PlantType.MagicMushroom => new MagicMushroomPlant(),      // 魔力菇   蓝
            PlantType.MushroomMother => new MushroomMotherPlant(),    // 蘑菇妈妈 蓝
            PlantType.UmbrellaMushroom => new UmbrellaMushroomPlant(),// 伞菇     金
            PlantType.RainShroom => new RainShroomPlant(),            // 雨菇     金

            // ================= 花类 =================
            PlantType.StepFlower => new StepFlowerPlant(),            // 节节花   绿
            PlantType.ShatteredGoldFlower => new ShatteredGoldFlowerPlant(), // 碎金花 绿
            PlantType.Lotus => new LotusPlant(),                      // 莲花     绿
            PlantType.Moonbloom => new MoonbloomPlant(),              // 月见花   绿
            PlantType.StinkFlower => new StinkFlowerPlant(),          // 臭臭花   绿
            PlantType.TrumpetFlower => new TrumpetFlowerPlant(),      // 喇叭花   蓝
            PlantType.Epiphyllum => new EpiphyllumPlant(),            // 昙花     蓝
            PlantType.SpiderLily => new SpiderLilyPlant(),            // 彼岸花   蓝
            PlantType.FlameFlower => new FlameFlowerPlant(),          // 火焰花   金
            PlantType.Honeysuckle => new HoneysucklePlant(),          // 金银花   金

            // ================= 草类 =================
            PlantType.DripGrass => new DripGrassPlant(),              // 滴水草   绿
            PlantType.MysteriousGrass => new MysteriousGrassPlant(),  // 神秘草   绿
            PlantType.WildGrass => new WildGrassPlant(),              // 野草     绿
            PlantType.FoxtailGrass => new FoxtailGrassPlant(),        // 狗尾草   绿
            PlantType.Tumbleweed => new TumbleweedPlant(),            // 风滚草   绿
            PlantType.TallGrass => new TallGrassPlant(),              // 高草丛   蓝
            PlantType.PregnancyGrass => new PregnancyGrassPlant(),    // 孕生草   蓝
            PlantType.HayBale => new HayBalePlant(),                  // 干草捆   蓝
            PlantType.DeathGrass => new DeathGrassPlant(),            // 死亡草   金
            PlantType.SoulGrass => new SoulGrassPlant(),              // 吸魂草   金

            // ================= 果类 =================
            PlantType.CatalystFruit => new CatalystFruitPlant(),      // 催枝果   绿
            PlantType.SugarHeartFruit => new SugarHeartFruitPlant(),  // 糖心果   绿
            PlantType.MilkFruit => new MilkFruitPlant(),              // 牛奶果   绿
            PlantType.ColumnFruit => new ColumnFruitPlant(),          // 番果     绿
            PlantType.SandFruit => new SandFruitPlant(),              // 沙果     绿
            PlantType.GoldenFruit => new GoldenFruitPlant(),          // 黄金果   蓝
            PlantType.StarFruit => new StarFruitPlant(),              // 星星果   蓝
            PlantType.GinsengFruit => new GinsengFruitPlant(),        // 人参果   蓝
            PlantType.EggYolkFruit => new EggYolkFruitPlant(),        // 蛋黄果   金
            PlantType.DragonPalaceFruit => new DragonPalaceFruitPlant(), // 龙宫果 金

            // ================= 兰类 =================
            PlantType.SpringOrchid => new SpringOrchidPlant(),        // 春兰     绿
            PlantType.SlipperOrchid => new SlipperOrchidPlant(),      // 兜兰     绿
            PlantType.NewYearOrchid => new NewYearOrchidPlant(),      // 报岁兰   绿
            PlantType.RabbitEarOrchid => new RabbitEarOrchidPlant(),  // 兔耳兰   绿
            PlantType.LongLeafOrchid => new LongLeafOrchidPlant(),    // 长叶兰   绿
            PlantType.BulbOrchid => new BulbOrchidPlant(),            // 贝母兰   蓝
            PlantType.ColdOrchid => new ColdOrchidPlant(),            // 寒兰     蓝
            PlantType.HoodedOrchid => new HoodedOrchidPlant(),        // 鹤顶兰   蓝
            PlantType.YellowCicadaOrchid => new YellowCicadaOrchidPlant(), // 黄蝉兰 金
            PlantType.TigerHeadOrchid => new TigerHeadOrchidPlant(), // 虎头兰   金

            _ => new CornPlant(),
        };
    }

    /// <summary>
    /// 获取指定数量【种类互不相同】的随机植物
    /// 稀有度权重：绿 : 蓝 : 金 = 57 : 36 : 7（由难度决定，见 GameSettings）
    /// </summary>
    /// <param name="count">需要多少个不同植物</param>
    /// <returns>植物实例List（种类不重复）</returns>
    public List<Plant> GetRandomDifferentPlantList(int count = 4)
    {
        int totalTypes = System.Enum.GetValues(typeof(PlantType)).Length;
        if (count <= 0 || count > totalTypes) return null;

        //按稀有度分组所有PlantType（先过一遍「本局流派」筛选）
        List<PlantType> allTypes = System.Enum.GetValues(typeof(PlantType))
            .Cast<PlantType>()
            .Where(ContentFilter.Allows)
            .ToList();

        //理论上不会发生（无流派植物永远通过），兜底：筛选后连 count 种都凑不齐时退回全量
        if (allTypes.Count < count)
        {
            allTypes = System.Enum.GetValues(typeof(PlantType)).Cast<PlantType>().ToList();
        }
        Dictionary<Rarity, List<PlantType>> poolByRarity = new()
        {
            { Rarity.White, new List<PlantType>() },
            { Rarity.Green, new List<PlantType>() },
            { Rarity.Blue, new List<PlantType>() },
            { Rarity.Golden, new List<PlantType>() }
        };

        foreach (var t in allTypes)
        {
            /*
            if (t == PlantType.Corn || t == PlantType.Weeds)
            {
                //玉米、杂草不进入随机抽取池
                continue;
            }*/
            Plant temp = GetPlant(t);
            poolByRarity[temp.rarity].Add(t);
            //temp.Destroy();
        }

        //权重配置（默认 57:36:7，噩梦模式改为 70:25:5）
        GameSettings.GetRarityWeights(out float greenWeight, out float blueWeight, out float goldenWeight);
        var weightTable = new List<(Rarity rarity, float weight)>()
        {
            (Rarity.Green, greenWeight),
            (Rarity.Blue, blueWeight),
            (Rarity.Golden, goldenWeight)
        };

        HashSet<PlantType> selectedTypes = new();
        List<Plant> result = new();

        //循环抽取，直到凑够指定数量
        while (result.Count < count)
        {
            //按权重随机选稀有度 
            Rarity pickRarity = RandomSelectRarity(weightTable);
            //candidatePool：候选池，从当前稀有度的全部植物里筛选，排除已抽取过的植物，生成可用候选列表
            List<PlantType> candidatePool = poolByRarity[pickRarity]
                .Where(x => !selectedTypes.Contains(x))
                .ToList();

            //当前稀有度没有可以选取的植物
            if (candidatePool.Count == 0)
                continue;//重新roll稀有度

            //在池子里随机选一种
            PlantType pickedType = candidatePool[Random.Range(0, candidatePool.Count)];
            selectedTypes.Add(pickedType);
            result.Add(GetPlant(pickedType));
        }

        return result;
    }

    /// <summary>
    /// 根据权重随机选择稀有度
    /// </summary>
    private Rarity RandomSelectRarity(List<(Rarity rarity, float weight)> weightList)
    {
        float totalWeight = weightList.Sum(w => w.weight);
        float roll = Random.Range(0f, totalWeight);
        float current = 0f;//相当于一个稀有度区间的右端值

        foreach (var (rarity, weight) in weightList)
        {
            current += weight;
            if (roll <= current)
            {
                return rarity;
            }
        }
        //兜底
        return Rarity.Green;
    }
}
