using System.Xml.Linq;
#region 植物类型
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
    /// 幽灵草（白色，草类标签，小草回收站产物）
    /// </summary>
    GhostGrass,
    /// <summary>
    /// 叶子伞（绿色，无流派）
    /// </summary>
    LeafUmbrella,
    /// <summary>
    /// 盼金莲（金色，无流派）
    /// </summary>
    GoldenLotus,
    /// <summary>
    /// 春兰（绿色，兰类）
    /// </summary>
    SpringOrchid,
    /// <summary>
    /// 兜兰（绿色，兰类）
    /// </summary>
    SlipperOrchid,
    /// <summary>
    /// 报岁兰（绿色，兰类）
    /// </summary>
    NewYearOrchid,
    /// <summary>
    /// 兔耳兰（绿色，兰类）
    /// </summary>
    RabbitEarOrchid,
    /// <summary>
    /// 长叶兰（绿色，兰类）
    /// </summary>
    LongLeafOrchid,
    /// <summary>
    /// 贝母兰（蓝色，兰类）
    /// </summary>
    BulbOrchid,
    /// <summary>
    /// 寒兰（蓝色，兰类）
    /// </summary>
    ColdOrchid,
    /// <summary>
    /// 鹤顶兰（蓝色，兰类）
    /// </summary>
    HoodedOrchid,
    /// <summary>
    /// 黄蝉兰（金色，兰类）
    /// </summary>
    YellowCicadaOrchid,
    /// <summary>
    /// 虎头兰（金色，兰类）
    /// </summary>
    TigerHeadOrchid,
}
#endregion
#region 流派类别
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
    /// <summary>
    /// 兰（春兰 / 兜兰 / 报岁兰 / 兔耳兰 / 长叶兰）
    /// </summary>
    Orchid,
}
#endregion
#region Buff类型
/// <summary>
/// Buff 类型<br/>
/// <br/>
/// <b>每一个 Buff 都是「某个具体植物 / 遗物专属」的效果</b>：行为与文案全部写在
/// <c>Buff/Buffs/</c> 下对应的 <see cref="Buff"/> 子类里，这里只做类型标识。<br/>
/// <br/>
/// <b>层数可以为负</b>：负层就代表减益。<br/>
/// <br/>
/// 加新类型：① 这里加一项；② 写 <see cref="Buff"/> 子类；③ <see cref="BuffFactory.Create"/> 加分支。
/// </summary>
public enum BuffType
{
    /// <summary>占位：不是任何真实 Buff</summary>
    None = 0,

    /// <summary>
    /// 喇叭花增益：下一场成熟时额外获得 N 金币（N = 层数），成熟后消失<br/>
    /// 由喇叭花成熟时给周围 8 格花类植物施加，<b>可叠加</b>
    /// </summary>
    TrumpetGain,

    /// <summary>
    /// 臭臭花效果：成长值 -N、获取金币数 -N（N = 层数），来源存在期间有效<br/>
    /// 由臭臭花给上下左右 4 格植物施加，<b>可叠加</b>（挨着几株臭臭花就减几）<br/>
    /// <b>好坏参半</b>（更容易成熟是好事、金币变少是坏事），所以叫「效果」
    /// </summary>
    StinkFlowerEffect,

    /// <summary>
    /// 菟丝子诅咒：成长值 +N（N = 层数），来源存在期间有效<br/>
    /// 由菟丝子给上下左右 4 格植物施加，<b>可叠加</b><br/>
    /// <b>纯负效果</b>（成长值越高越难成熟），所以叫「诅咒」
    /// </summary>
    DodderCurse,

    /// <summary>
    /// 龙宫果增益：成长值 -N（N = 层数），来源存在期间有效<br/>
    /// 由龙宫果给<b>全场所有果类（含自己）</b>施加<br/>
    /// <b>纯正效果</b>（成长值越低越容易成熟），所以叫「增益」
    /// </summary>
    DragonPalaceGain,

    /// <summary>
    /// 黄金果增益：获取金币数 +3N（N = 层数），来源存在期间有效<br/>
    /// 由黄金果给上下左右 4 格的<b>果类植物</b>施加<br/>
    /// <b>纯正效果</b>，所以叫「增益」
    /// </summary>
    GoldenFruitGain,

    /// <summary>
    /// 蛋黄果增益：获取金币数 +N（N = 累计触发次数）<br/>
    /// 由蛋黄果给自己施加，<b>每天结束（BeforeOneDayEnd）时清空</b>
    /// </summary>
    EggYolkFruitGain,

    /// <summary>
    /// 沙果增益：成长值 -N（N = 本行果类株数，含自己）<br/>
    /// 由沙果给自己施加，场地一变就重算
    /// </summary>
    SandFruitGain,

    // ==================================================================
    // 兰类：围绕「滋养 / 娇贵」展开
    // ==================================================================

    /// <summary>
    /// 滋养：<b>每天开始时成长 N 次</b>（N = 层数），随后层数清空<br/>
    /// 没有数值效果，纯粹是「存着次数等待日结」的资源
    /// </summary>
    Nutrient,

    /// <summary>
    /// 娇贵：无特殊效果；<b>宿主每次成长有概率减少 1 层</b>（普通浇水 75%、滋养浇水 10%）<br/>
    /// 用来消耗「滋养」层数（持有遗物「兰花土」时降至 40% / 5%，见 <c>DelicateBuff.ChanceFor</c>）
    /// </summary>
    Delicate,

    /// <summary>
    /// 虎头兰增益：获取金币数 +N（N = 成熟时的自身娇贵层数）<br/>
    /// 由虎头兰给自己施加，<b>永恒增益</b>（叠加后永久保留），且<b>不消耗娇贵</b>
    /// </summary>
    TigerOrchidGain,

    /// <summary>
    /// 混合养料增益：<b>同时拥有滋养和娇贵</b>时获取金币数 +2N（N = 层数）<br/>
    /// 条件型光环，由遗物「混合养料」施加
    /// </summary>
    MixedFertilizerGain,

    /// <summary>
    /// 珍贵标本增益：宿主每有 3 层娇贵，获取金币数 +1（N = 层数）<br/>
    /// 实时光环，由遗物「珍贵标本」施加
    /// </summary>
    PreciousSpecimenGain,

    // ==================================================================
    // 遗物增益：来源 = 遗物实例，遗物卖掉时 RemoveAllFrom 精确撤销
    // ==================================================================

    /// <summary>黄金草增益：草类植物获取金币数 +N（N = 层数）</summary>
    GoldenGrassGain,

    /// <summary>金针菇增益：蘑菇类四周植物获取金币数 +N（N = 相邻蘑菇数）</summary>
    EnokiMushroomGain,

    /// <summary>花海增益：花类植物获取金币数 +N（N = 层数，非永久，每天按达标情况重算）</summary>
    FlowerSeaGain,

    /// <summary>巨大果实增益：果类植物成长值 +N、获取金币数 +2N（N = 层数）</summary>
    GiantFruitGain,

    /// <summary>发光果增益：全场所有植物获取金币数 +N（N = 场上果类株数）</summary>
    GlowingFruitGain,

    /// <summary>开心小花增益：花类植物获取金币数 +N（N = 累计触发次数）</summary>
    HappyFlowerGain,

    /// <summary>优良果实增益：果类植物获取金币数 +N（N = 累计触发次数）</summary>
    SuperiorFruitGain,

    /// <summary>超级花肥增益：花类植物成长值 -N（N = 层数）</summary>
    SuperFlowerFertilizerGain,

    /// <summary>
    /// 爆炸种子：纯标记，无数值效果；<b>宿主下次成熟时额外成熟 2 次，随后死亡</b><br/>
    /// 由遗物「爆炸种子」施加（来源 = 遗物实例），结算前先摘掉 → 额外成熟不会重复触发
    /// </summary>
    ExplosiveSeed,
    /// <summary>蘑菇年轮增益：获取金币数 +N（N = 层数，最多 5，每天重置）</summary>
    MushroomRingGain,

    /// <summary>奇异果增益：获取金币数 ×1.5（乘区，每天重 roll 一行/一列的果类）</summary>
    StrangeFruitGain,
    // ==================================================================
    // 永恒增益：数值一旦加上就属于宿主，施加者死亡也不会被撤销
    // ==================================================================

    /// <summary>死亡草吞噬：场上每死一株植物，自身获取金币数 +N（N = 累计死亡株数）</summary>
    DeathGrassConsume,

    /// <summary>人参果增益：果类植物获取金币数 +N（N = 累计触发次数）</summary>
    GinsengFruitGain,

    /// <summary>彼岸花增益：花类植物获取金币数 +2N（N = 累计触发次数）</summary>
    SpiderLilyGain,

    /// <summary>节节花成长：生长值 +N、获取金币数 +2N（N = 成熟次数）</summary>
    StepFlowerGain,

    /// <summary>风滚草成长：获取金币数 +N（N = 累计移动次数）</summary>
    TumbleweedGain,

    /// <summary>火焰花吞噬：获取金币数 +N（N = 烧毁植物当时的金币值）</summary>
    FlameFlowerConsume,

    /// <summary>盼金莲增益：获取金币数 +N（N = 目标当前金币值 ×2 → 效果就是 ×3）</summary>
    GoldenLotusGain,

    // ==================================================================
    // 灾难诅咒：来源 = 灾难实例，灾难结束时 RemoveAllFrom 精确撤销
    // ==================================================================

    /// <summary>贬值诅咒：获取金币数 -N（N = 层数）</summary>
    DevaluationCurse,

    /// <summary>合理密植诅咒：四周有邻居的植物获取金币数 -N（N = 0 或 1）</summary>
    OvercrowdingCurse,

    /// <summary>萎靡诅咒：获取金币数归 0</summary>
    WitherCurse,

    /// <summary>嫉妒诅咒：生长值 +N（每天第一次成熟后 +1，次日还原）</summary>
    EnvyCurse,

    /// <summary>虫灾诅咒：生长值 +N（每天随机一半植物 +1，次日还原）</summary>
    InsectPlagueCurse,

    /// <summary>病毒诅咒：获取金币数 -N（N = 层数）；每天由灾难 +1 层并传染四周</summary>
    VirusCurse,
}
#endregion
#region 遗物类型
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
    /// 花海（每天开始，花类超过10株时所有花类金币+3，非永久）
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
    /// 茁壮成长（草类出现时四周随机2株生长1次）
    /// </summary>
    ThrivingGrowth,
    /// <summary>
    /// 出生证明（草类出现时其他植物各生长1次）
    /// </summary>
    BirthCertificate,
    /// <summary>
    /// 死亡证明（草类死亡时把自身金币给四周随机一株）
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
    /// <summary>
    /// 兰花土（娇贵被移除的概率降至40%）
    /// </summary>
    OrchidSoil,
    /// <summary>
    /// 辐射（每天结束时滋养与娇贵层数互换）
    /// </summary>
    Radiation,
    /// <summary>
    /// 娇贵返利（娇贵被移除时每层80%概率获得1金币）
    /// </summary>
    DelicateRebate,
    /// <summary>
    /// 小型温室（每天开始时所有兰类植物获得1层滋养）
    /// </summary>
    SmallGreenhouse,
    /// <summary>
    /// 混合养料（同时拥有滋养和娇贵的植物获取金币数+2）
    /// </summary>
    MixedFertilizer,
    /// <summary>
    /// 园艺剪（植物被滋养浇水时20%概率获得1层娇贵）
    /// </summary>
    GardenShears,
    /// <summary>
    /// 珍贵标本（植物每有3层娇贵，获取金币数+1）
    /// </summary>
    PreciousSpecimen,
    /// <summary>
    /// 湿润时钟（每3天额外获得10滴水）
    /// </summary>
    WetClock,
    /// <summary>
    /// 爆炸种子（草类向：植物成熟时额外成熟2次随后死亡，每日限5次）
    /// </summary>
    ExplosiveSeed,
    /// <summary>
    /// 花粉传播（花类成熟时，四周植物各 75% 概率生长1次）
    /// </summary>
    PollenSpread,
    /// <summary>
    /// 蘑菇年轮（蘑菇成熟时自身金币+1，最多叠5层，每天重置）
    /// </summary>
    MushroomRing,
    /// <summary>
    /// 奇异果（每天随机一行/一列，线上果类金币+50%）
    /// </summary>
    StrangeFruit,
    /// <summary>
    /// 养料罐（每天结束，场上每5层滋养获得1金币）
    /// </summary>
    NutrientJar,
}
#endregion
/// <summary>
/// 流派：植物和遗物共用同一套分类<br/>
/// <br/>
/// <see cref="None"/> = 不限流派（万金油）。<b><see cref="None"/> 永远不受流派筛选影响</b>，
/// 不管玩家选了哪几个流派，无类型内容都照常出现。<br/>
/// <br/>
/// <b>用途</b>：<br/>
/// · 遗物 → 决定它服务于哪种植物（<see cref="RelicTribeMap"/>）；<br/>
/// · 植物 → 决定它属于哪个流派（<see cref="PlantTribeMap"/>）；<br/>
/// · 玩家进度 → 决定解锁了哪些流派（<see cref="PlayerProgress"/>）；<br/>
/// · 本局选择 → 决定这一局的商店只刷哪几个流派（<see cref="RunTribeSelection"/>）。<br/>
/// <br/>
/// <b>和植物标签是一一对应的</b>：草 ↔ <see cref="SpecialName.Grass"/>、
/// 花 ↔ Flower、蘑菇 ↔ Mushroom、果 ↔ Fruit、兰 ↔ Orchid。
/// </summary>
public enum Tribe
{
    /// <summary>无类型：不限流派，永远可选、永远在池子里</summary>
    None,
    /// <summary>草类</summary>
    Grass,
    /// <summary>花类</summary>
    Flower,
    /// <summary>蘑菇类</summary>
    Mushroom,
    /// <summary>果类</summary>
    Fruit,
    /// <summary>兰类（占位：植物还没做）</summary>
    Orchid,
}
#region 灾难类型
/// <summary>
/// 灾难类型<br/>
/// <br/>
/// 以前灾难只有 <see cref="DisasterBase.DisasterName"/> 这个中文字符串标识，
/// 改名会静默失效（拼写错了也查不出来）。有了这个枚举之后：<br/>
/// · 图鉴 / 对局报告 / 统计 可以按类型聚合；<br/>
/// · 以后做「按进度解锁某些灾难」时按它过滤；<br/>
/// · 加新灾难时忘了登记会立刻在这里暴露。<br/>
/// <br/>
/// 命名与 <c>XXX_Disaster</c> 的类名前缀保持一致。
/// </summary>
public enum DisasterType
{
    /// <summary>占位：不是任何真实灾难</summary>
    None = 0,

    /// <summary>缺水</summary>
    WaterShortage,
    /// <summary>杂草丛生</summary>
    WeedOvergrow,
    /// <summary>瘟疫</summary>
    Plague,
    /// <summary>干旱</summary>
    Drought,
    /// <summary>虫灾</summary>
    InsectPlague,
    /// <summary>萎靡</summary>
    Wither,
    /// <summary>嫉妒</summary>
    Envy,
    /// <summary>季风</summary>
    Monsoon,
    /// <summary>寄生孢子</summary>
    ParasiticSpore,
    /// <summary>贬值</summary>
    Devaluation,
    /// <summary>涨价</summary>
    PriceIncrease,
    /// <summary>熟过头</summary>
    Overripe,
    /// <summary>变异</summary>
    Mutation,
    /// <summary>争抢</summary>
    Scramble,
    /// <summary>缺货</summary>
    OutOfStock,
    /// <summary>夺舍</summary>
    Possession,
    /// <summary>塑料化</summary>
    Plasticize,
    /// <summary>合理密植</summary>
    Overcrowding,
    /// <summary>谣言</summary>
    Rumor,
    /// <summary>魔咒</summary>
    Curse,
    /// <summary>盗窃</summary>
    Theft,
    /// <summary>病毒</summary>
    Virus,
}
#endregion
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