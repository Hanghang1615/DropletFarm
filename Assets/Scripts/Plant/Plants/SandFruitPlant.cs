using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 沙果：果类，绿色品质，售价6，成长值6，金币值3<br/>
/// 本行每有一株果类植物（包含自己，只计数量不计种类），自身成长值 -1；成长值最低为 1<br/>
/// <br/>
/// 实现说明：这不是「影响别人」的光环，而是「被别人数量影响自己」，所以不复用 AuraPlant。<br/>
/// 加成走 <see cref="BuffType.SandFruitGain"/>（来源 = 自己，<b>层数 = 本行果类株数</b>），
/// 场地变化时按 <c>want - have</c> 调整层数；
/// <b>成长值保底 1</b> 由 <see cref="Data.minValue"/> 保证，所以「本来就只有 1、减不动」不用特殊处理。
/// </summary>
public class SandFruitPlant : Plant
{
    /// <summary>
    /// 是否正在重算（减成长值可能连锁触发成熟/死亡，进而再次回到这里）
    /// </summary>
    private bool refreshing;

    /// <summary>
    /// 重算期间场地又变了：本轮结束后再算一次
    /// </summary>
    private bool dirty;

    public SandFruitPlant() : base(name: "沙果", PlantType.SandFruit, growthTime: 6, coin: 3, price: 6, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，本行每有1株果类植物（含自己），自身成长值-1（最低为1）。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnFieldChanged);
        agg.Subscribe<PlantDeathEventArgs>(OnFieldChanged);
        agg.Subscribe<PlantMovedEventArgs>(OnFieldChanged);
        //流派标签变了（「我全都要」补/撤果类标签）也要重算
        agg.Subscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        Refresh();
    }

    public override void Destroy()
    {
        //沙果影响的是自己，死亡时不需要还原别人；解绑即可
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantPlantedEventArgs>(OnFieldChanged);
        agg.Unsubscribe<PlantDeathEventArgs>(OnFieldChanged);
        agg.Unsubscribe<PlantMovedEventArgs>(OnFieldChanged);
        agg.Unsubscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        base.Destroy();
    }

    private void OnFieldChanged(PlantPlantedEventArgs e) => Refresh();

    private void OnFieldChanged(PlantDeathEventArgs e) => Refresh();

    private void OnFieldChanged(PlantMovedEventArgs e) => Refresh();

    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e) => Refresh();

    /// <summary>
    /// 重算自身成长值：可反复调用，结果始终与当前本行的果类数量一致
    /// </summary>
    private void Refresh()
    {
        if (refreshing)
        {
            dirty = true;
            return;
        }

        refreshing = true;
        try
        {
            const int maxPass = 8;
            int pass = 0;

            do
            {
                dirty = false;

                if (!RefreshOnce()) break;

            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }
    }

    /// <summary>
    /// 执行一轮重算。返回 false 表示自己已不在场上。
    /// </summary>
    private bool RefreshOnce()
    {
        //自己已经死了（Destroy 会把 UI 置空），不该再改任何东西
        if (UI == null) return false;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return false;

        //统计本行果类数量：包含自己，只计数量不计种类
        int fruitCountInRow = 0;
        for (int nx = 0; nx < mp.size; nx++)
        {
            Plant p = mp.plants[y][nx];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Fruit)) continue;

            fruitCountInRow++;
        }

        //目标层数 = 本行果类株数；按差值增减（Add 内部会刷 UI，并按新成长值检查「水够就成熟」）
        int want = fruitCountInRow;
        int have = buffs.GetStack(BuffType.SandFruitGain, this);
        if (want == have) return true;

        buffs.Add(BuffType.SandFruitGain, this, want - have);
        return true;
    }
}
