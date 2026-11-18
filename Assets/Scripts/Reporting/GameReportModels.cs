using System.Collections.Generic;

/// <summary>
/// 对局报告的数据模型（纯数据，<b>可直接被 <c>JsonUtility</c> 序列化</b>）<br/>
/// <br/>
/// ⚠ 一律用 <c>List&lt;T&gt;</c> 而不是 <c>Dictionary</c>：Unity 的 JsonUtility 不支持字典，
/// 而且列表能保证顺序稳定，方便以后在游戏里还原报告。<br/>
/// <br/>
/// 所有 <c>id</c> 字段都存<b>枚举名</b>（如 <c>Epiphyllum</c> / <c>CoinMagnet</c>），
/// 给程序读；<c>name</c> 存中文名，给玩家看。
/// </summary>
public static class ReportKinds
{
    //---- 事件类型 ----
    public const string EventPlanted = "planted";
    public const string EventDeath = "death";
    public const string EventRelicBought = "relic_bought";
    public const string EventRelicSold = "relic_sold";
    public const string EventDisaster = "disaster";

    //---- 统计条目类型 ----
    public const string StatPlant = "plant";
    public const string StatRelic = "relic";

    /// <summary>排行类别（同一份 StatRecord 复用，靠这个字段区分是哪张榜）</summary>
    public const string RankCoin = "coin";
    public const string RankWater = "water";
    public const string RankGrowth = "growth";
    public const string RankMature = "mature";

    /// <summary>
    /// 遗物<b>辅助</b>收益（靠金币加成让植物多赚的那部分）<br/>
    /// 与 <see cref="RankCoin"/> 分开：这笔钱在植物收益里已经算过了，混在一起会重复统计
    /// </summary>
    public const string RankAssistCoin = "assistCoin";
}

/// <summary>一条「某类东西赚了多少」的记录</summary>
[System.Serializable]
public class StatRecord
{
    /// <summary>plant / relic</summary>
    public string kind = ReportKinds.StatPlant;

    /// <summary>枚举名（PlantType / RelicType 的 ToString）</summary>
    public string id = "";

    /// <summary>中文名</summary>
    public string name = "";

    /// <summary>数值：赚的金币 / 水 / 次数</summary>
    public int amount;

    public StatRecord() { }

    public StatRecord(string kind, string id, string name, int amount)
    {
        this.kind = kind;
        this.id = id;
        this.name = name;
        this.amount = amount;
    }

    /// <summary>「植物」/「遗物」</summary>
    public string KindLabel => kind == ReportKinds.StatRelic ? "遗物" : "植物";
}

/// <summary>一次交租</summary>
[System.Serializable]
public class RentRecord
{
    /// <summary>第几天交的租</summary>
    public int day;

    /// <summary>交租前玩家持有的金币</summary>
    public int coinBefore;

    /// <summary>这次实际要交的租金（受难度/遗物影响，所以每局都可能不同）</summary>
    public int rent;

    /// <summary>交完剩多少</summary>
    public int coinAfter;

    /// <summary>
    /// 这一次是否真的交上了<br/>
    /// false = 钱不够导致游戏结束（此时 <see cref="coinAfter"/> 与 <see cref="coinBefore"/> 相同）
    /// </summary>
    public bool paid = true;

    public RentRecord() { }

    public RentRecord(int day, int coinBefore, int rent, int coinAfter, bool paid = true)
    {
        this.day = day;
        this.coinBefore = coinBefore;
        this.rent = rent;
        this.coinAfter = coinAfter;
        this.paid = paid;
    }
}

/// <summary>一条事件流水</summary>
[System.Serializable]
public class EventRecord
{
    /// <summary>第几天</summary>
    public int day;

    /// <summary>事件类型，见 <see cref="ReportKinds"/></summary>
    public string kind = "";

    /// <summary>枚举名 / 灾难名</summary>
    public string id = "";

    /// <summary>中文名</summary>
    public string name = "";

    /// <summary>排（1 起，对应数组的 y）</summary>
    public int row;

    /// <summary>列（1 起，对应数组的 x）</summary>
    public int column;

    /// <summary>已经拼好的显示文本，txt 直接用；以后游戏里还原也方便</summary>
    public string text = "";

    public EventRecord() { }
}

/// <summary>消费汇总</summary>
[System.Serializable]
public class SpendSummary
{
    /// <summary>买了几株植物</summary>
    public int plantCount;
    /// <summary>买植物花了多少</summary>
    public int plantCoin;

    /// <summary>刷新了几次商店（含免费刷新）</summary>
    public int refreshCount;
    /// <summary>刷新花了多少</summary>
    public int refreshCoin;

    /// <summary>买了几次除草剂</summary>
    public int herbicideCount;
    /// <summary>除草剂花了多少</summary>
    public int herbicideCoin;

    /// <summary>买了几个遗物</summary>
    public int relicCount;
    /// <summary>买遗物花了多少</summary>
    public int relicCoin;

    /// <summary>回收遗物一共返还了多少（<b>不计入遗物收益</b>）</summary>
    public int relicRefundCoin;

    /// <summary>买了几次商店一次性升级</summary>
    public int upgradeCount;
    /// <summary>一次性升级花了多少</summary>
    public int upgradeCoin;

    /// <summary>一共交了多少租</summary>
    public int rentCoin;

    /// <summary>总支出 = 植物 + 刷新 + 除草剂 + 遗物 + 升级 + 租金</summary>
    public int TotalSpent => plantCoin + refreshCoin + herbicideCoin + relicCoin + upgradeCoin + rentCoin;
}

/// <summary>
/// 一整局的报告<br/>
/// 既能直接 <c>JsonUtility.ToJson</c> 成 json，也是 txt 的生成依据
/// </summary>
[System.Serializable]
public class RunReport
{
    /// <summary>报告格式版本，以后改结构时程序可以据此兼容</summary>
    public string version = "1";

    /// <summary>生成时间，如 <c>2026-11-01 13:26:31</c></summary>
    public string generatedAt = "";

    //---- 基本信息 ----

    /// <summary>难度中文名，如「普通模式」</summary>
    public string difficultyName = "";

    /// <summary>难度枚举名，如 <c>Normal</c></summary>
    public string difficultyId = "";

    /// <summary>true = 通关，false = 失败</summary>
    public bool victory;

    /// <summary>
    /// 是否进入了<b>无尽模式</b><br/>
    /// true 时 <see cref="victory"/> 也是 true（无尽模式里失败仍算过关），
    /// <see cref="endDay"/> 是坚持到的天数
    /// </summary>
    public bool endless;

    /// <summary>失败：第几天失败的；胜利：通关的那一天</summary>
    public int endDay;

    /// <summary>结束时玩家持有的金币（失败那一刻 / 通关并交完最后一笔租之后）</summary>
    public int coinAtEnd;

    /// <summary>失败时还差多少钱才能交上租；胜利时为 0</summary>
    public int shortfall;

    /// <summary>胜利时多出来的钱（通关后剩余）；失败时为 0</summary>
    public int surplus;

    //---- 明细 ----

    public SpendSummary spend = new();
    public List<RentRecord> rents = new();
    public List<EventRecord> events = new();

    //---- 收益总结 ----

    /// <summary>最赚钱的那一个（植物或遗物），没有收益时为空串</summary>
    public string topEarnerName = "";
    /// <summary>plant / relic；没有收益时为空串</summary>
    public string topEarnerKind = "";
    /// <summary>最赚钱的收益额</summary>
    public int topEarnerAmount;

    //---- 排行（已按收益降序，已截断到各自上限）----

    /// <summary>植物收益前 10（只含有收益的）</summary>
    public List<StatRecord> plantCoinTop = new();

    /// <summary>遗物收益前 5（只含有收益的）</summary>
    public List<StatRecord> relicCoinTop = new();

    /// <summary>
    /// 遗物<b>辅助</b>收益前 5（靠金币加成让植物多赚的那部分）<br/>
    /// ⚠ 这部分钱<b>已经包含</b>在 <see cref="plantCoinTop"/> 里了，不要再加进总收入
    /// </summary>
    public List<StatRecord> relicAssistCoinTop = new();

    /// <summary>辅助收益合计（= <see cref="relicAssistCoinTop"/> 各项之和；已含在植物收益里）</summary>
    public int assistCoinTotal;

    /// <summary>遗物赚水排行（有几个写几个）</summary>
    public List<StatRecord> relicWaterRank = new();

    /// <summary>植物：使植物额外生长次数 前 5</summary>
    public List<StatRecord> plantGrowthTop = new();

    /// <summary>植物：使植物额外成熟次数 前 5</summary>
    public List<StatRecord> plantMatureTop = new();

    /// <summary>遗物：使植物额外生长次数 前 5</summary>
    public List<StatRecord> relicGrowthTop = new();

    /// <summary>遗物：使植物额外成熟次数 前 5</summary>
    public List<StatRecord> relicMatureTop = new();
}
