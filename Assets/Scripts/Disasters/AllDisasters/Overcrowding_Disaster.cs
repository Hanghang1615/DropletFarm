using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 合理密植：灾难期间，<b>四周有邻居的植物</b>金币获取量 <b>-1</b>（不看邻居数量），结束后重置<br/>
/// <br/>
/// 细节：<br/>
/// - 「四周」= 上下左右 4 格（**不含斜角**），只要至少有 1 个邻居就扣 1 点，**最多只扣 1 点**。<br/>
/// - **白色植物（玉米/杂草/孢子等）也算邻居**。<br/>
/// - **实时重算**：种植 / 死亡 / 季风移动 都会立刻重算（邻居从无到有 → 扣1，从有到无 → 加回1）。<br/>
/// - 扣的是**基础 coin**（同「贬值」），走 <see cref="Plant.ReduceCoin"/> 保底 0，
///   并用字典记录**实际扣减量**，结束时精确还原（原本就是 0 金币的不会被凭空加回来）。<br/>
/// - 天数在 <see cref="OnAfterDayStart"/> 递减（与「贬值」一致）：激活当晚就生效，共 3 个整天。
/// </summary>
public class Overcrowding_Disaster : DisasterBase
{
    public override string DisasterName => "合理密植";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：四周有邻居的植物金币获取量-1，结束后重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>
    /// 每株植物**实际**被扣掉的金币数（用于精确还原）<br/>
    /// 邻居有无会变化，所以这里记的是当前扣减量（0 或 1），重算时按差值增减
    /// </summary>
    private readonly Dictionary<Plant, int> _applied = new();

    /// <summary>重算重入保护（扣金币可能让狗尾草枯死 → 连锁触发重算）</summary>
    private bool refreshing;
    private bool dirty;

    public override void Activate()
    {
        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnPlantMoved);
        agg.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //灾难一开始就对场上所有植物生效，不用等到第二天
        Refresh();

        base.Activate();
    }

    public override void End()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Unsubscribe<PlantMovedEventArgs>(OnPlantMoved);
        agg.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        //精确还原所有还活着的植物
        foreach (var kv in _applied)
        {
            Plant p = kv.Key;
            if (p == null || p.UI == null) continue;   //已经死掉的不用管

            p.coin += kv.Value;
            p.UI.UpdateInfos();
        }
        _applied.Clear();

        base.End();
    }

    private void OnPlantPlanted(PlantPlantedEventArgs args) => Refresh();
    private void OnPlantMoved(PlantMovedEventArgs args) => Refresh();

    /// <summary>死掉的植物直接丢掉记录（不还原），再按新的邻居情况重算周围</summary>
    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        if (e.plant != null) _applied.Remove(e.plant);
        Refresh();
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾（End 里精确还原金币），不再算一次生效
        if (!TickDay()) return;

        End();
    }

    /// <summary>
    /// 全场重算（带重入保护：扣金币可能连锁弄死狗尾草等植物）
    /// </summary>
    private void Refresh()
    {
        if (MainPlaying.Instance == null) return;

        if (refreshing)
        {
            dirty = true;
            return;
        }

        refreshing = true;
        try
        {
            int pass = 0;
            do
            {
                dirty = false;
                RefreshOnce();
            } while (dirty && ++pass < 8);
        }
        finally
        {
            refreshing = false;
        }
    }

    private void RefreshOnce()
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //1) 算出每株「现在应该扣多少」：四周有邻居就扣 1，没有就不扣
        Dictionary<Plant, int> should = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;

                should[p] = HasNeighbor(x, y) ? 1 : 0;
            }
        }

        //2) 已死/已离场的植物：从记录里清掉（不还原）
        List<Plant> gone = null;
        foreach (var kv in _applied)
        {
            if (kv.Key == null || kv.Key.UI == null)
            {
                gone ??= new List<Plant>();
                gone.Add(kv.Key);
            }
        }
        if (gone != null)
        {
            foreach (Plant p in gone) _applied.Remove(p);
        }

        //3) 按差值调整
        foreach (var kv in should)
        {
            Plant p = kv.Key;
            int want = kv.Value;
            int have = _applied.TryGetValue(p, out int v) ? v : 0;

            if (want == have) continue;

            if (want > have)
            {
                //多扣（ReduceCoin 保底 0，返回值是实际扣减量）
                int applied = p.ReduceCoin(want - have);
                _applied[p] = have + applied;
            }
            else
            {
                //少扣：把多扣的加回去
                p.coin += have - want;
                _applied[p] = want;
            }

            p.UI?.UpdateInfos();
        }
    }

    /// <summary>
    /// 某格的上下左右 4 格里是否至少有一株植物（白色也算）
    /// </summary>
    private static bool HasNeighbor(int x, int y)
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return false;

        int size = mpp.size;

        if (y > 0 && IsAlive(x, y - 1)) return true;
        if (y < size - 1 && IsAlive(x, y + 1)) return true;
        if (x > 0 && IsAlive(x - 1, y)) return true;
        if (x < size - 1 && IsAlive(x + 1, y)) return true;

        return false;
    }

    private static bool IsAlive(int x, int y)
    {
        Plant p = MainPlaying.Instance.plants[y][x];
        return p != null && p.UI != null;
    }
}
