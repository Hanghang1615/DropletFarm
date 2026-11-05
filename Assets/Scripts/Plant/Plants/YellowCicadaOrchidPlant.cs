using UnityEngine;

/// <summary>
/// 黄蝉兰：兰类，金色品质，售价40，成长值4，金币值3<br/>
/// <b>成熟时，场上每有 1 层娇贵就额外获得 2 金币，然后所有植物的娇贵层数减半（向上取整）</b><br/>
/// <br/>
/// 细节：<br/>
/// - 金币按<b>减半前</b>的全场娇贵总层数结算（含自己）。<br/>
/// - 减半按<b>向上取整</b>保留：3→2、2→1、1→1（层数不会再降）。<br/>
/// - 它自己是「娇贵的收割机」：鹤顶兰 / 兜兰 / 贝母兰 / 兔耳兰 铺得越多，一发越狠。
/// </summary>
public class YellowCicadaOrchidPlant : Plant
{
    /// <summary>每层娇贵额外获得多少金币</summary>
    private const int CoinPerDelicate = 2;

    public YellowCicadaOrchidPlant() : base(name: "黄蝉兰", PlantType.YellowCicadaOrchid, growthTime: 4, coin: 3, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，场上每有1层娇贵就额外获得{CoinPerDelicate}金币(+{CountFieldDelicate() * CoinPerDelicate})，然后所有植物的娇贵层数减半（向上取整）。";

    /// <summary>
    /// 全场娇贵总层数（含自己；已死的跳过）。<br/>
    /// 描述文本要用，所以必须容忍「还没进游戏 / 场地未初始化」
    /// </summary>
    private static int CountFieldDelicate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return 0;

        int total = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                total += p.buffs.GetStack(BuffType.Delicate);
            }
        }

        return total;
    }

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        var mp = MainPlaying.Instance;

        MatureCount++;

        //金币按「减半前」的全场娇贵总层数结算（含自己）
        int extra = CountFieldDelicate() * CoinPerDelicate;
        int total = coin + extra;

        GainCoin(total);
        UI.SummonCoinNumber(total);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        //2) 所有植物娇贵减半（向上取整 = 只扣掉「向下取整」的那部分）
        if (mp != null && mp.plants != null)
        {
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p == null || p.UI == null) continue;

                    int stack = p.buffs.GetStack(BuffType.Delicate);
                    if (stack <= 0) continue;

                    //向上取整：3→2 扣 1，2→1 扣 1，1→1 扣 0
                    int remove = stack / 2;
                    if (remove > 0) p.buffs.Remove(BuffType.Delicate, remove);
                }
            }
        }

        PlantMaturingEventArgs e = new() { plant = this };
        mp?.eventAggregator.Publish(ref e);
    }
}
