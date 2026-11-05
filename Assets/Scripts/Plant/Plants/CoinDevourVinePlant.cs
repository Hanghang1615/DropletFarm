using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 吞金蔓：白色品质，无流派，售价1，成长值1，金币值0<br/>
/// 成熟时让玩家失去 2 金币（钱包保底 0）
/// </summary>
public class CoinDevourVinePlant : Plant
{
    /// <summary>
    /// 每次成熟让玩家失去的金币
    /// </summary>
    private const int LoseCoin = 2;

    public CoinDevourVinePlant() : base(name: "吞金蔓", PlantType.CoinDevourVine, growthTime: 1, coin: 0, price: 1, rarity: Rarity.White)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description =>
        $"成熟时使玩家失去{LoseCoin}金币（不会少于0）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        //自身金币值是 0，不给玩家发钱（所以不走 base.Maturing）
        water = 0;
        ClearPerMatureBonuses();

        var mp = MainPlaying.Instance;

        //钱包保底 0：Mathf.Min 同时给到"实际扣了多少"，钱包不足时不会扣成负数
        int actual = Mathf.Min(LoseCoin, Mathf.Max(mp.coin, 0));
        if (actual > 0)
        {
            mp.coin -= actual;

            //飘一个负数提示玩家钱被吃了
            UI?.SummonCoinNumber(-actual);

            //成熟常发生在连锁中途，只刷金币文本，不能调完整 UpdateUIs
            mp.RefreshCoinUI();
        }

        UI?.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        mp.eventAggregator.Publish(ref e);
    }
}
