using UnityEngine;

/// <summary>
/// 合理密植：灾难期间，<b>四周有邻居的植物</b>金币获取量 <b>-1</b>（不看邻居数量），结束后重置<br/>
/// <br/>
/// 细节：<br/>
/// - 「四周」= 上下左右 4 格（**不含斜角**），只要至少有 1 个邻居就扣 1 点，**最多只扣 1 点**。<br/>
/// - **白色植物（玉米/杂草/孢子等）也算邻居**。<br/>
/// - **实时重算**：种植 / 死亡 / 季风移动 都会立刻重算。<br/>
/// - 加成走 <see cref="BuffType.OvercrowdingCurse"/>（来源 = 本灾难，<b>层数 0 或 1</b>），
///   重算时按 <c>want - have</c> 调整，不用记「实际扣了多少」。<br/>
/// - 天数在 <see cref="OnAfterDayStart"/> 递减（与「贬值」一致）：激活当晚就生效，共 3 个整天。
/// </summary>
public class Overcrowding_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Overcrowding;

    public override string DisasterName => "合理密植";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：四周有邻居的植物金币获取量-1，结束后重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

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

        //撤销本灾难施加的全部诅咒
        RemoveAllBuffsOfMine();

        base.End();
    }

    private void OnPlantPlanted(PlantPlantedEventArgs args) => Refresh();
    private void OnPlantMoved(PlantMovedEventArgs args) => Refresh();

    /// <summary>死掉一株会让周围的邻居情况变化，重算即可（死者的 Buff 随植物一起销毁）</summary>
    private void OnPlantDeath(PlantDeathEventArgs e) => Refresh();

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾（End 里撤销诅咒），不再算一次生效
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

        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;

                //四周有邻居就 1 层，没有就 0 层
                int want = HasNeighbor(x, y) ? 1 : 0;
                int have = p.buffs.GetStack(BuffType.OvercrowdingCurse, this);

                if (want == have) continue;

                //Add 内部会刷 UI，并按新成长值检查「水够就成熟」
                p.buffs.Add(BuffType.OvercrowdingCurse, this, want - have);
            }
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
