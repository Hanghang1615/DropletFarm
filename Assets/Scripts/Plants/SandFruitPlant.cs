using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 沙果：果类，绿色品质，售价6，成长值6，金币值3<br/>
/// 本行每有一株果类植物（包含自己，只计数量不计种类），自身成长值 -1；成长值最低为 1<br/>
/// <br/>
/// 实现说明：这不是「影响别人」的光环，而是「被别人数量影响自己」，所以不复用 NeighborStatAura。<br/>
/// 用 appliedReduce 记录**累计实际减了多少**，每次场地变化重算目标值并按差值增减，
/// 这样「本来就只有1、减不动」的情况不会算错，移走一株时也能精确加回 1。
/// </summary>
public class SandFruitPlant : Plant
{
    /// <summary>
    /// 已经实际扣掉的总成长值（用于精确增减，不做「还原成固定值」那种容易算错的写法）
    /// </summary>
    private int appliedReduce;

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

    public override string Description => $"成熟时获得{Coin}金币。种下后，本行每有一株果类植物（含自己），自身成长值-1（最低为1）。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnFieldChanged);
        agg.Subscribe<PlantDeathEventArgs>(OnFieldChanged);
        agg.Subscribe<PlantMovedEventArgs>(OnFieldChanged);

        Refresh();
    }

    public override void Destroy()
    {
        //沙果影响的是自己，死亡时不需要还原别人；解绑即可
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantPlantedEventArgs>(OnFieldChanged);
        agg.Unsubscribe<PlantDeathEventArgs>(OnFieldChanged);
        agg.Unsubscribe<PlantMovedEventArgs>(OnFieldChanged);

        base.Destroy();
    }

    private void OnFieldChanged(PlantPlantedEventArgs e) => Refresh();

    private void OnFieldChanged(PlantDeathEventArgs e) => Refresh();

    private void OnFieldChanged(PlantMovedEventArgs e) => Refresh();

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

        //目标：本行共 N 株果类 → 成长值应为 原值 - N
        //因为 appliedReduce 记的是"已经减掉多少"，差值就是这次还要再减多少（负数则是要加回）
        int delta = fruitCountInRow - appliedReduce;
        if (delta == 0) return true;

        if (delta > 0)
        {
            //多减：走 ReduceGrowthTime，保底 1，返回实际减了多少（减不动时为 0）
            int actual = ReduceGrowthTime(delta);
            if (actual <= 0) return true;   //已经是 1，减不动

            appliedReduce += actual;

            //减成长值可能让自己立刻成熟（CheckMatureAfterGrowthTimeReduced 已经处理）
            UI?.UpdateInfos();
        }
        else
        {
            //少减：把多扣的加回去
            growthTime -= delta;            // delta 是负数，所以这里是加
            appliedReduce += delta;         // 同理是减少累计值

            UI?.UpdateInfos();
        }

        return true;
    }
}
