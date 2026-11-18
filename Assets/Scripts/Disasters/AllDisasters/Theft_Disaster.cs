using UnityEngine;

/// <summary>
/// 盗窃：立即失去 20% 金币（向下取整）<br/>
/// <br/>
/// 「立即」按本项目既有惯例处理（同瘟疫 / 争抢 / 塑料化）：<br/>
/// 抽到时不动作，**新的一天开始时**（AfterOneDayStart）执行一次，然后当天结束时退订消失。<br/>
/// <br/>
/// 细节：<br/>
/// - 只扣玩家钱包，向下取整（19 金币扣 3）；金币为 0 时什么都不发生（灾难照样走完一天提示）。<br/>
/// - 扣钱时机在日终收租<b>之前的一天</b>，不会直接造成租金失败，但会压缩攒租余量。
/// </summary>
public class Theft_Disaster : DisasterBase
{
    /// <summary>扣除比例（20%）</summary>
    private const float StealRate = 0.2f;

    public override DisasterType type => DisasterType.Theft;

    public override string DisasterName => "盗窃";
    public override string Description => $"立即失去{Mathf.RoundToInt(StealRate * 100f)}%金币。";
    public override bool IsInstant => true;

    public override int RemainDays { get; set; } = 0;

    public override void Activate()
    {
        base.Activate();

        var agg = mp.eventAggregator;
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Subscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
    }

    /// <summary>新的一天：执行一次盗窃</summary>
    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null) return;

        int stolen = Mathf.FloorToInt(mpp.coin * StealRate);
        if (stolen <= 0) return;

        mpp.coin -= stolen;

        //金币文本 + 灾难提示都要跟上
        mpp.RefreshCoinUI();
        mpp.UpdateUIs();
    }

    /// <summary>当天结束：退订并结束，保证提示能显示一整天</summary>
    private void OnAfterDayEnd(AfterOneDayEndEventArgs args)
    {
        End();
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        agg.Unsubscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);

        base.End();
    }
}
