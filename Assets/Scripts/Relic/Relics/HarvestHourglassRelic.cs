using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 丰收沙漏：蓝色品质，价格35，唯一<br/>
/// <b>单株植物自己成熟 5 次后，全场所有植物（含它）生长 1 次；每天最多触发 2 次；每天重新计成熟次数</b><br/>
/// <br/>
/// 细节（用户确认）：<br/>
/// - **每株单独计数**：A 成熟 5 次、B 成熟 5 次，各自触发。<br/>
/// - 触发后**该株计数归零**，重新累 5 次。<br/>
/// - 「每天最多 2 次」限的是**遗物整体**：一天触发满 2 次后当天不再触发（也不再计数），第二天恢复。<br/>
/// - 触发时全场所有植物（**含刚成熟的这一株**）`WaterOnce(WaterSource.None)` 1 次。<br/>
/// - 必须先快照成 List 再遍历：生长会连锁成熟/死亡/生成新植物。<br/>
/// - 连锁保护：触发时全场生长可能又让某些植物成熟并再次触发本遗物，这里用 `triggering` 标记
///   保证**一次触发只在最外层结算**（否则会指数级膨胀）。
/// </summary>
public class HarvestHourglassRelic : Relic
{
    /// <summary>某株需要累计多少次成熟才触发</summary>
    private const int MaturesPerTrigger = 5;

    /// <summary>每天最多触发次数</summary>
    private const int MaxTriggersPerDay = 2;

    /// <summary>每株自己当天累计的成熟次数</summary>
    private readonly Dictionary<Plant, int> counter = new();

    /// <summary>今天已经触发过几次</summary>
    private int triggersToday;

    /// <summary>是否正在结算本次触发（防止连锁时重复进场）</summary>
    private bool triggering;

    public HarvestHourglassRelic() : base(RelicType.HarvestHourglass, "丰收沙漏", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"单株植物成熟{MaturesPerTrigger}次后所有植物生长1次（每日限{MaxTriggersPerDay}次），每天重新计成熟次数。";

    public override void Activate()
    {
        counter.Clear();
        triggersToday = 0;
        triggering = false;

        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Deactivate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        counter.Clear();
        triggersToday = 0;
        triggering = false;
    }

    /// <summary>新的一天：清空所有计数与当日次数</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs e)
    {
        counter.Clear();
        triggersToday = 0;
    }

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物不用再计数，清掉避免残留引用
        if (e.plant != null) counter.Remove(e.plant);
    }

    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        //当天次数用完了：不再计数（第二天恢复）
        if (triggersToday >= MaxTriggersPerDay) return;

        //正在结算本次触发引发的连锁成熟：不再累计，等本轮结算完
        if (triggering) return;

        int count = counter.TryGetValue(p, out int v) ? v : 0;
        count++;

        if (count < MaturesPerTrigger)
        {
            counter[p] = count;
            return;
        }

        //达标：该株计数归零 + 当日次数 +1
        counter[p] = 0;
        triggersToday++;

        GrowAll();
    }

    /// <summary>
    /// 全场所有植物（含刚成熟的这一株）各生长 1 次
    /// </summary>
    private void GrowAll()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁成熟/死亡/生成新植物
        List<Plant> all = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                all.Add(p);
            }
        }

        triggering = true;
        try
        {
            foreach (Plant p in all)
            {
                //前面的生长可能已经把它弄死了
                if (p == null || p.UI == null) continue;

                p.WaterOnce(WaterSource.None, this);
            }
        }
        finally
        {
            triggering = false;
        }

        mp.UpdateUIs();
    }
}
