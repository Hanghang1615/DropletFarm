using UnityEngine;

/// <summary>
/// 娇贵返利：绿色品质，价格15，唯一<br/>
/// <b>每次娇贵被移除时，<see cref="TriggerChance"/> 概率获得 1 金币</b><br/>
/// <br/>
/// 细节：<br/>
/// - <b>按层判定</b>：一次被移除 3 层就独立掷 3 次，期望 +2.4¥（黄蝉兰那种成批扣除也能连续返利）。<br/>
/// - 「被移除」含所有途径：成长消耗、黄蝉兰减半、辐射互换、花艺剪、植物死亡时的 Buff 清空。<br/>
/// - 金币走 <see cref="Relic.SummonCoinNumber"/> → 自动累计到 <c>totalCoinGained</c>，
///   遗物描述末尾会显示「（已累计+X¥）」。
/// </summary>
public class DelicateRebateRelic : Relic
{
    /// <summary>每层娇贵被移除时的返利概率</summary>
    private const float TriggerChance = 0.8f;

    /// <summary>触发一次给多少金币</summary>
    private const int CoinPerTrigger = 1;

    public DelicateRebateRelic() : base(RelicType.DelicateRebate, "娇贵返利", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"娇贵被移除时，每层{TriggerChance * 100f:F0}%概率获得{CoinPerTrigger}金币。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<BuffRemovedEventArgs>(OnBuffRemoved);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<BuffRemovedEventArgs>(OnBuffRemoved);
    }

    private void OnBuffRemoved(BuffRemovedEventArgs e)
    {
        Buff buff = e.buff;
        if (buff == null || buff.type != BuffType.Delicate) return;

        //一条记录可能一次被清掉多层（负层取绝对值）
        int layers = buff.stack < 0 ? -buff.stack : buff.stack;
        if (layers <= 0) return;

        //每层独立判定
        int hits = 0;
        for (int i = 0; i < layers; i++)
        {
            if (Random.value < TriggerChance) hits++;
        }

        if (hits <= 0) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        int gain = hits * CoinPerTrigger;

        mp.coin += gain;
        SummonCoinNumber(gain);
    }
}
