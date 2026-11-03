using System.Xml.Linq;

public enum PlantType
{
    /// <summary>
    /// 玉米
    /// </summary>
    Corn,
    /// <summary>
    /// 杂草
    /// </summary>
    Weeds,
    /// <summary>
    /// 洋葱
    /// </summary>
    Onion,
    /// <summary>
    /// 小喷菇
    /// </summary>
    PuffShroom,
    /// <summary>
    /// 大喷菇
    /// </summary>
    FumeShroom,
    /// <summary>
    /// 小多肉
    /// </summary>
    Succulent,
    /// <summary>
    /// 魔力菇
    /// </summary>
    MagicMushroom,
    /// <summary>
    /// 喇叭花
    /// </summary>
    TrumpetFlower,
    /// <summary>
    /// 节节花
    /// </summary>
    StepFlower,
    /// <summary>
    /// 蘑菇妈妈
    /// </summary>
    MushroomMother,
    /// <summary>
    /// 丛菇
    /// </summary>
    ClusterShroom,
    /// <summary>
    /// 昙花
    /// </summary>
    Epiphyllum,
    /// <summary>
    /// 碎金花
    /// </summary>
    ShatteredGoldFlower,
    /// <summary>
    /// 幽灵甜莓
    /// </summary>
    GhostSweetBerry,
    /// <summary>
    /// 滴水草
    /// </summary>
    DripGrass,
    /// <summary>
    /// 西瓜
    /// </summary>
    Watermelon,
    /// <summary>
    /// 伞菇
    /// </summary>
    UmbrellaMushroom,
    /// <summary>
    /// 莲花
    /// </summary>
    Lotus,
    /// <summary>
    /// 月见花
    /// </summary>
    Moonbloom,
    /// <summary>
    /// 火焰花
    /// </summary>
    FlameFlower,
    /// <summary>
    /// 洒水菇
    /// </summary>
    WaterShroom,
    /// <summary>
    /// 高草丛
    /// </summary>
    TallGrass,
    /// <summary>
    /// 死亡草
    /// </summary>
    DeathGrass,
    /// <summary>
    /// 神秘草
    /// </summary>
    MysteriousGrass,
    /// <summary>
    /// 野草
    /// </summary>
    WildGrass,
    /// <summary>
    /// 孢子
    /// </summary>
    SporeMushroom,
    /// <summary>
    /// 孕生草
    /// </summary>
    PregnancyGrass,
    /// <summary>
    /// 风滚草
    /// </summary>
    Tumbleweed,
    /// <summary>
    /// 花草菇果
    /// </summary>
    FlowerGrassMushroom,
    /// <summary>
    /// 蓄水菇
    /// </summary>
    WaterStorageShroom,
    /// <summary>
    /// 十字菇
    /// </summary>
    CrossShroom,
    /// <summary>
    /// 雨菇
    /// </summary>
    RainShroom,
    /// <summary>
    /// 臭臭花
    /// </summary>
    StinkFlower,
    /// <summary>
    /// 彼岸花
    /// </summary>
    SpiderLily,
    /// <summary>
    /// 金银花
    /// </summary>
    Honeysuckle,
    /// <summary>
    /// 狗尾草
    /// </summary>
    FoxtailGrass,
    /// <summary>
    /// 干草捆
    /// </summary>
    HayBale,
    /// <summary>
    /// 吸魂草
    /// </summary>
    SoulGrass,
    /// <summary>
    /// 催枝果
    /// </summary>
    CatalystFruit,
    /// <summary>
    /// 糖心果
    /// </summary>
    SugarHeartFruit,
    /// <summary>
    /// 牛奶果
    /// </summary>
    MilkFruit,
    /// <summary>
    /// 番果
    /// </summary>
    ColumnFruit,
    /// <summary>
    /// 沙果
    /// </summary>
    SandFruit,
    /// <summary>
    /// 黄金果
    /// </summary>
    GoldenFruit,
    /// <summary>
    /// 蛋黄果
    /// </summary>
    EggYolkFruit,
    /// <summary>
    /// 星星果
    /// </summary>
    StarFruit,
    /// <summary>
    /// 人参果
    /// </summary>
    GinsengFruit,
    /// <summary>
    /// 龙宫果
    /// </summary>
    DragonPalaceFruit,
    /// <summary>
    /// 菟丝子（白色，无流派）
    /// </summary>
    Dodder,
    /// <summary>
    /// 吞金蔓（白色，无流派）
    /// </summary>
    CoinDevourVine,
    /// <summary>
    /// 塑料植物（白色，无流派）
    /// </summary>
    PlasticPlant,
    /// <summary>
    /// 叶子伞（绿色，无流派）
    /// </summary>
    LeafUmbrella,
    /// <summary>
    /// 盼金莲（金色，无流派）
    /// </summary>
    GoldenLotus,
}

public enum SpecialName
{
    /// <summary>
    /// 蘑菇
    /// </summary>
    Mushroom,
    /// <summary>
    /// 花
    /// </summary>
    Flower,
    /// <summary>
    /// 草
    /// </summary>
    Grass,
    /// <summary>
    /// 果
    /// </summary>
    Fruit,
}

/// <summary>
/// 遗物类型
/// </summary>
public enum RelicType
{
    /// <summary>
    /// 小水滴
    /// </summary>
    SmallDroplet,
    /// <summary>
    /// 无限水
    /// </summary>
    InfiniteWater,
    /// <summary>
    /// 植物园
    /// </summary>
    BotanicalGarden,
    /// <summary>
    /// 空间利用
    /// </summary>
    SpaceUtilization,
    /// <summary>
    /// 黄金草
    /// </summary>
    GoldenGrass,
    /// <summary>
    /// 小草回收站
    /// </summary>
    GrassRecycling,
    /// <summary>
    /// 吸水草根
    /// </summary>
    WaterAbsorbingRoot,
    /// <summary>
    /// 开心小花
    /// </summary>
    HappyFlower,
    /// <summary>
    /// 花之痴迷
    /// </summary>
    FlowerObsession,
    /// <summary>
    /// 花露
    /// </summary>
    FlowerDew,
    /// <summary>
    /// 潮湿蘑菇
    /// </summary>
    DampMushroom,
    /// <summary>
    /// 成长基金
    /// </summary>
    GrowthFund,
    /// <summary>
    /// 汇流
    /// </summary>
    Confluence,
    /// <summary>
    /// 免费刷新
    /// </summary>
    FreeRefresh,
    /// <summary>
    /// 背包
    /// </summary>
    Backpack,
    /// <summary>
    /// 熟果香
    /// </summary>
    RipeFruitAroma,
    /// <summary>
    /// 异花授粉
    /// </summary>
    CrossPollination,
    /// <summary>
    /// 果篮
    /// </summary>
    FruitBasket,
    /// <summary>
    /// 发光果
    /// </summary>
    GlowingFruit,
    /// <summary>
    /// 腐殖土
    /// </summary>
    Humus,
    /// <summary>
    /// 菌毯
    /// </summary>
    MyceliumMat,
    /// <summary>
    /// 花蜜罐
    /// </summary>
    NectarJar,
    /// <summary>
    /// 金针菇（蘑菇四周的植物金币+1，可叠加）
    /// </summary>
    EnokiMushroom,
    /// <summary>
    /// 吸金磁（蘑菇每成熟3次得3金币）
    /// </summary>
    CoinMagnet,
    /// <summary>
    /// 蘑菇潜力（蘑菇每日成熟上限+10）
    /// </summary>
    MushroomPotential,
    /// <summary>
    /// 我全都要（中间四格植物被视为所有类型）
    /// </summary>
    WantItAll,
    /// <summary>
    /// 人工降雨（每天开始时所有植物生长1次）
    /// </summary>
    ArtificialRain,
    /// <summary>
    /// 花海（每天开始，花类超过10株时随机三分之一金币+1）
    /// </summary>
    FlowerSea,
    /// <summary>
    /// 超级花肥（所有花类生长值-1）
    /// </summary>
    SuperFlowerFertilizer,
    /// <summary>
    /// 小蜜蜂（每天开始，每株花类发2金币）
    /// </summary>
    LittleBee,
    /// <summary>
    /// 茁壮成长（草类出现时 80% 金币+1）
    /// </summary>
    ThrivingGrowth,
    /// <summary>
    /// 出生证明（草类出现时周围8格生长1次）
    /// </summary>
    BirthCertificate,
    /// <summary>
    /// 死亡证明（草类死亡时 33% 把自身金币给四周随机一株）
    /// </summary>
    DeathCertificate,
    /// <summary>
    /// 优良果实（每天第一个成熟的果类 coin+1）
    /// </summary>
    SuperiorFruit,
    /// <summary>
    /// 信息素（每天开始，每 2 种果类随机 1 株果类成熟1次）
    /// </summary>
    Pheromone,
    /// <summary>
    /// 巨大果实（果类生长值+1、金币+2）
    /// </summary>
    GiantFruit,
    /// <summary>
    /// 小铜币（植物成熟时 10% 获得1金币）
    /// </summary>
    SmallCopperCoin,
    /// <summary>
    /// 洒水壶（回收时获得6滴水）
    /// </summary>
    WateringCan,
    /// <summary>
    /// 冰淇淋（没用完的水保留到第二天）
    /// </summary>
    IceCream,
    /// <summary>
    /// 丰收沙漏（单株成熟5次→全场生长1次，每日限2次）
    /// </summary>
    HarvestHourglass,
    /// <summary>
    /// 旧账本（交租成功后返还8%金币）
    /// </summary>
    OldLedger,
    /// <summary>
    /// 阵雨（每天开始随机1排或1列生长3次）
    /// </summary>
    Shower,
    /// <summary>
    /// 神秘金（回收时随机2个空地变金色植物）
    /// </summary>
    MysteryGold,
}

public enum Rarity
{
    White,
    Green,
    Blue,
    Golden,
}

/// <summary>
/// 难度等级（主界面选择）<br/>
/// <br/>
/// ⚠ <b>目前只是「记录玩家选了哪个」，对局数值完全没有差异</b>。<br/>
/// 以后做难度系统时，在 <see cref="DifficultySettings"/> 里给每一档填具体倍率，
/// 再在 MainPlaying 里读它即可，界面不用改。
/// </summary>
public enum Difficulty
{
    /// <summary>宝宝模式</summary>
    Baby,
    /// <summary>简单模式</summary>
    Easy,
    /// <summary>普通模式</summary>
    Normal,
    /// <summary>困难模式</summary>
    Hard,
    /// <summary>噩梦模式</summary>
    Nightmare,
}