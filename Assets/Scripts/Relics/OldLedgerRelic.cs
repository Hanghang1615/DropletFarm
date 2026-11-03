using UnityEngine;

/// <summary>
/// 旧账本：蓝色品质，价格35，唯一<br/>
/// <b>交租成功后返还 8% 金币</b>（按**本次交掉的租金**算，向下取整）<br/>
/// <br/>
/// 实现：<see cref="MainPlaying.OneDayEnd"/> 里成功扣租后会发布 <see cref="RentPaidEventArgs"/>，
/// 本遗物订阅它。**钱不够导致游戏失败时不发事件**，所以不会白给钱。<br/>
/// <br/>
/// 金币走 <see cref="Relic.SummonCoinNumber"/> → 自动累计 `totalCoinGained`，描述末尾显示「（已累计+X¥）」。
/// </summary>
public class OldLedgerRelic : Relic
{
    /// <summary>返还比例</summary>
    private const float RefundRate = 0.08f;

    public OldLedgerRelic() : base(RelicType.OldLedger, "旧账本", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"交租成功后返还{Mathf.RoundToInt(RefundRate * 100)}%金币（按本次租金算）。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<RentPaidEventArgs>(OnRentPaid);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<RentPaidEventArgs>(OnRentPaid);
    }

    private void OnRentPaid(RentPaidEventArgs e)
    {
        if (e.amount <= 0) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        int refund = Mathf.FloorToInt(e.amount * RefundRate);
        if (refund <= 0) return;

        mp.coin += refund;
        SummonCoinNumber(refund);   //格子左侧飘金币，同时累计 totalCoinGained

        //交租发生在 OneDayEnd 中途，只刷金币文本更安全
        mp.RefreshCoinUI();
    }
}
