using UnityEngine;

/// <summary>
/// 小铜币：绿色品质，价格15，唯一<br/>
/// <b>任意植物成熟时，10% 概率获得 1 金币</b><br/>
/// <br/>
/// - 金币直接进钱包，走 <see cref="Relic.SummonCoinNumber"/> → 自动累计到 `totalCoinGained`，
///   描述末尾会显示「（已累计+X¥）」。<br/>
/// - 成熟常发生在浇水连锁中途（plants 数据未稳定），所以只调 `RefreshCoinUI()`，不能调完整 `UpdateUIs()`。<br/>
/// - 用 `Random.value &lt; 0.1f`（与「熟果香」「花蜜罐」等同类概率遗物一致）。
/// </summary>
public class SmallCopperCoinRelic : Relic
{
    /// <summary>触发概率（0~1）</summary>
    private const float TriggerChance = 0.25f;

    /// <summary>每次触发的金币</summary>
    private const int CoinPerTrigger = 1;

    public SmallCopperCoinRelic() : base(RelicType.SmallCopperCoin, "小铜币", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"植物成熟时，{Mathf.RoundToInt(TriggerChance * 100)}%概率获得{CoinPerTrigger}金币。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        if (e.plant == null) return;

        if (Random.value >= TriggerChance) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        mp.coin += CoinPerTrigger;
        SummonCoinNumber(CoinPerTrigger);   //格子左侧飘金币，同时累计 totalCoinGained

        //成熟常在浇水连锁中途，只刷金币文本
        mp.RefreshCoinUI();
    }
}
