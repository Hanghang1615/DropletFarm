using UnityEngine;

/// <summary>
/// 遗物基类：和 Plant 一样是纯数据类，不继承 MonoBehaviour<br/>
/// 子类在 Activate 里订阅事件实现效果，在 Deactivate 里取消订阅
/// </summary>
public abstract class Relic
{
    /// <summary>
    /// 遗物类型
    /// </summary>
    public RelicType type;

    /// <summary>
    /// 本遗物服务的<b>流派</b>（草 / 花 / 蘑菇 / 果 / 无类型）<br/>
    /// 由 <see cref="RelicType"/> 唯一决定，见 <see cref="RelicTribeMap"/>；不可在运行时改
    /// </summary>
    public Tribe tribe => RelicTribeMap.Of(type);

    /// <summary>
    /// 遗物名称
    /// </summary>
    public string name;
    /// <summary>
    /// 商店价格
    /// </summary>
    public int price;
    /// <summary>
    /// 品质
    /// </summary>
    public Rarity rarity;

    /// <summary>
    /// 是否唯一：唯一遗物买下后商店不会再刷出
    /// </summary>
    public bool isUnique;

    /// <summary>
    /// 回收返还比例
    /// </summary>
    public const float SellRate = 0.2f;

    /// <summary>
    /// 回收价格（卖回给商店能拿到的金币）<br/>
    /// 难度对该稀有度的价格加成同样生效（买贵、卖也贵）<br/>
    /// **可覆写**：个别遗物回收时不给金币（如「洒水壶」只给 6 滴水）
    /// </summary>
    public virtual int SellPrice =>
        Mathf.FloorToInt(price * GameSettings.PriceMultiplierFor(rarity) * SellRate);

    /// <summary>
    /// 回收时给玩家的奖励描述（Tooltip / 确认面板 / 卖掉提示都用它）<br/>
    /// 默认就是「3¥」这种；个别遗物覆写成「6水」
    /// </summary>
    public virtual string SellRewardText => $"{SellPrice}¥";

    /// <summary>
    /// 是否在 Tooltip（商店格子 / 玩家遗物栏）里显示「回收价格：X」这一行<br/>
    /// <br/>
    /// 默认显示。<b>「洒水壶」「神秘金」这类「收益来自被回收」的遗物要覆写成 false</b>：
    /// 它们的效果在描述里已经写清楚了，再标一个回收金币会让人误以为它只是个换钱的部件
    /// （用户 2026-11-01 要求）。<br/>
    /// <br/>
    /// ⚠ 只影响 Tooltip，<b>不影响</b>回收确认面板 —— 真正要卖的时候
    /// <see cref="SellRewardText"/> 仍然是准确的交易信息。
    /// </summary>
    public virtual bool ShowSellPriceInTooltip => true;

    /// <summary>
    /// 遗物描述，子类重写（不含品质/唯一等前缀）
    /// </summary>
    virtual public string Description => "";

    /// <summary>
    /// 本遗物累计为玩家产出的金币（每次真正加钱时会累加）<br/>
    /// <b>包含「辅助多赚的」部分</b>（见 <see cref="RecordAssistedCoin"/>），
    /// 因为对玩家来说这两笔都是它带来的
    /// </summary>
    public int totalCoinGained { get; private set; }

    /// <summary>
    /// 本遗物累计为玩家产出的水滴（每次真正加水时会累加）
    /// </summary>
    public int totalWaterGained { get; private set; }

    /// <summary>
    /// 给玩家看的描述：唯一遗物在最前面加[唯一]，末尾附上累计产出（都还有产出才附）
    /// </summary>
    public string DisplayDescription
    {
        get
        {
            string text = isUnique ? $"[唯一]{Description}" : Description;

            string gain = BuildGainText();
            if (string.IsNullOrEmpty(gain)) return text;

            return $"{text}\n（已累计{gain}）";
        }
    }

    /// <summary>
    /// 拼「已累计 +X¥ / +Y水」；两者都是 0 时返回空串（不占描述空间）
    /// </summary>
    private string BuildGainText()
    {
        if (totalCoinGained <= 0 && totalWaterGained <= 0) return "";

        if (totalCoinGained > 0 && totalWaterGained > 0)
            return $"+{totalCoinGained}金币 / +{totalWaterGained}水";

        if (totalCoinGained > 0)
            return $"+{totalCoinGained}金币";

        return $"+{totalWaterGained}水";
    }

    /// <summary>
    /// 所在的遗物格子UI，空格子时为null
    /// </summary>
    public RelicUIControl UI;

    /// <summary>
    /// 在遗物格子中的下标（0 ~ MainPlaying.MaxRelicSlotCount-1），不在格子里时为-1
    /// </summary>
    public int index = -1;

    public Relic(RelicType type, string name, int price, Rarity rarity = Rarity.Green, bool isUnique = false)
    {
        this.type = type;
        this.name = name;
        this.price = price;
        this.rarity = rarity;
        this.isUnique = isUnique;
    }

    /// <summary>
    /// 放进遗物格子后调用，在这里订阅自己关心的事件
    /// </summary>
    public virtual void Activate()
    {

    }

    /// <summary>
    /// 被卖掉/移除时调用，一定要取消订阅！防止内存泄漏、回调乱跑
    /// </summary>
    public virtual void Deactivate()
    {

    }

    /// <summary>
    /// 在遗物格子左侧飘一个水数字，用于"加水"的表现<br/>
    /// **计入累计加水量**（本方法只在真正给玩家加水时调用）<br/>
    /// 遗物不在格子里（UI为null）时静默跳过飘字，但仍然累计
    /// </summary>
    protected void SummonWaterNumber(int number)
    {
        if (number > 0)
        {
            totalWaterGained += number;
            GameStats.AddRelicWater(type, number);   //对局报告「遗物赚水排行」
        }

        if (UI == null) return;

        UI.SummonWaterNumber(number);
    }

    /// <summary>
    /// 在遗物格子左侧飘一个水数字，**只做表现、不计入累计加水量**<br/>
    /// 用于「只是提示触发强度」的场合（如 果篮 提示每种长了几次，但并没有真的加水）
    /// </summary>
    protected void SummonWaterNumberVisual(int number)
    {
        if (UI == null) return;

        UI.SummonWaterNumber(number);
    }

    /// <summary>
    /// 在遗物格子左侧飘一个金币数字，用于"加金币"的表现<br/>
    /// **计入累计获取金币**（本方法只在真正发钱时调用）<br/>
    /// 遗物不在格子里（UI为null）时静默跳过飘字，但仍然累计
    /// </summary>
    protected void SummonCoinNumber(int number)
    {
        if (number > 0)
        {
            totalCoinGained += number;
            GameStats.AddRelicCoin(type, number);   //对局报告「遗物收益排行」
        }

        if (UI == null) return;

        UI.SummonCoinNumber(number);
    }

    /// <summary>
    /// 记录一笔<b>辅助收益</b>：本遗物没有直接发钱，但通过加成让植物多赚了
    /// <paramref name="amount"/> 金币（如「黄金草」给草类 +2 金币）<br/>
    /// <br/>
    /// <b>两处记账，口径不同：</b><br/>
    /// · <see cref="totalCoinGained"/> —— 玩家看的「已累计」，辅助收益也算它的功劳；<br/>
    /// · 对局报告的<b>另一个榜</b>（<c>GameStats.AddRelicAssistCoin</c>）—— 与「遗物直接收益」分开，
    ///   因为这笔钱在对局报告里已经算给<b>植物</b>了，混在一起会重复统计。<br/>
    /// <br/>
    /// <b>不飘字</b>：钱是从植物格子出来的，遗物格子再飘一次会让人以为发了两笔。
    /// </summary>
    public void RecordAssistedCoin(int amount)
    {
        if (amount <= 0) return;

        totalCoinGained += amount;
        GameStats.AddRelicAssistCoin(type, amount);
    }

    /// <summary>
    /// 遍历全场存活植物（已死的跳过）<br/>
    /// 光环式遗物的「立刻生效 / 全部撤销」都用它
    /// </summary>
    protected static void ForEachLivingPlant(System.Action<Plant> action)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                action(p);
            }
        }
    }
}
