using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoonbloomPlant : Plant
{
    /// <summary>
    /// 上一次 <see cref="RefreshCoinValue"/> 写入的「基础值」（奇数天1 / 偶数天5）<br/>
    /// 用它反推出「别人加在这株植物上的永久加成」，重置时才能把这些加成保留下来
    /// </summary>
    private int appliedBaseCoin = 1;

    public MoonbloomPlant() : base(name: "月见花", PlantType.Moonbloom, growthTime: 2, coin: 1, price: 8)
    {
        RefreshCoinValue();
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"奇数天成熟时获得{BaseCoin(odd: true)}金币，偶数天成熟时获得{BaseCoin(odd: false)}金币。";

    /// <summary>奇数天/偶数天的基础金币值（描述用，和 <see cref="RefreshCoinValue"/> 保持一致）</summary>
    private static int BaseCoin(bool odd) => odd ? 1 : 5;

    public override void Summon()
    {
        RefreshCoinValue();
        MainPlaying.Instance.eventAggregator.Subscribe<BeforeOneDayStartEventArgs>(OnDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<BeforeOneDayStartEventArgs>(OnDayStart);
        base.Destroy();
    }

    private void OnDayStart(BeforeOneDayStartEventArgs args)
    {
        RefreshCoinValue();
    }

    private void RefreshCoinValue()
    {
        //构造函数里也会调用，此时可能还没有 MainPlaying（如商店刷新前的实例化、编辑器工具枚举）
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        int day = mp.dayCount;
        int newBase = day % 2 == 0 ? BaseCoin(odd: false) : BaseCoin(odd: true);

        //⚠ 不能直接把 coin 覆盖成基础值：别人加在 baseValue 上的永久增量要带过去。
        //  但只能看 baseValue 的差，**不能用 coin（= Value()）**——那会把 Buff / 遗物
        //  写在加成层里的数值也算进新基础值，等于同一份加成被算两遍（跨天越涨越离谱）。
        int extraBonus = Mathf.Max(coin.baseValue - appliedBaseCoin, 0);

        appliedBaseCoin = newBase;
        coin.baseValue = newBase + extraBonus;
    }

}