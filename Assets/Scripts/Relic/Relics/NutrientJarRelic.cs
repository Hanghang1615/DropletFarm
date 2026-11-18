using UnityEngine;

/// <summary>
/// 养料罐：蓝色品质，价格30，<b>非唯一</b>（可多张，各算各的），兰流派<br/>
/// <b>每天结束时，场上每累计 5 层滋养获得 1 金币</b><br/>
/// <br/>
/// 细节：<br/>
/// - 统计时机 = <see cref="BeforeOneDayEndEventArgs"/>（日终、扣租之前）：
///   数**全场所有植物身上的滋养总层数**（含兑现后被清掉之前的当前值），每满 5 层给 1 金币，向下取整。<br/>
/// - 用 Before 而不是 After：日终事件链里谣言等灾难会改植物，取「玩家当天结束时的实际存层」更公平；
///   且滋养本来的兑现时机是「第二天开始」，Before 结算能赶上交租。<br/>
/// - 只数滋养层数本身，不区分来源（春兰给的、贝母兰给的、温室给的都算）。<br/>
/// - 娇贵不参与（兰流娇贵变现已有黄蝉兰/虎头兰/珍贵标本三张卡，不再加杠杆）。<br/>
/// - 场上没有滋养（0 层）时什么都不发生。
/// </summary>
public class NutrientJarRelic : Relic
{
    /// <summary>多少层滋养换 1 金币</summary>
    private const int NutrientLayersPerCoin = 5;

    public NutrientJarRelic() : base(RelicType.NutrientJar, "养料罐", 30, Rarity.Blue)
    {

    }

    public override string Description =>
        $"每天结束时，场上每有{NutrientLayersPerCoin}层滋养获得1金币。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先数总层数（只读遍历，不会连锁）
        int totalLayers = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.buffs == null) continue;

                int layers = p.buffs.GetStack(BuffType.Nutrient);
                if (layers > 0) totalLayers += layers;
            }
        }

        int gain = totalLayers / NutrientLayersPerCoin;
        if (gain <= 0) return;

        mp.coin += gain;

        //格子左侧飘金币（内部累计 totalCoinGained）
        SummonCoinNumber(gain);

        //成熟/死亡链外安全刷新金币文本
        mp.RefreshCoinUI();
    }
}
