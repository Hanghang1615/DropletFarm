using UnityEngine;

/// <summary>
/// 发光果：金色品质，价格50<br/>
/// 场上每有一株果类植物，所有植物（含非果类）获取金币数 +1<br/>
/// <br/>
/// 例：场上有 3 株果类 → 场上全部 16 株植物各 +3 金币<br/>
/// 果类数量变化时（种植、死亡、移动、变形）实时重算。<br/>
/// <br/>
/// 加成走 <see cref="BuffType.GlowingFruitGain"/>（<b>层数 = 场上果类株数</b>，来源 = 本遗物），
/// 重算时按 <c>want - have</c> 调整层数，和同样走 Buff 的其它遗物完全隔离。
/// </summary>
public class GlowingFruitRelic : Relic
{
    /// <summary>
    /// 每株果类给所有植物提供的层数（1 层 = +1 金币）
    /// </summary>
    private const int CoinBonusPerFruit = 1;

    /// <summary>
    /// 是否正在重算（金币变化可能连锁触发植物死亡，进而再次请求重算）
    /// </summary>
    private bool refreshing;

    /// <summary>
    /// 重算期间场地又变了：本轮结束后再算一次
    /// </summary>
    private bool dirty;

    public GlowingFruitRelic() : base(RelicType.GlowingFruit, "发光果", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"场上每有一株果类植物，所有植物获取金币数+{CoinBonusPerFruit}。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnMoved);
        //流派标签变了（「我全都要」补/撤果类标签）也要重算
        agg.Subscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        Refresh();
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;
        if (mp != null)
        {
            var agg = mp.eventAggregator;
            agg.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);
            agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
            agg.Unsubscribe<PlantMovedEventArgs>(OnMoved);
            agg.Unsubscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);
        }

        //卖掉遗物：撤销本遗物施加的全部加成
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e) => Refresh();

    /// <summary>
    /// 重算全场加成：可反复调用，结果始终与当前场上果类数量一致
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
            const int maxPass = 8;   //防御性上限，避免极端连锁死循环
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
    /// 执行一轮重算。返回 false 表示已经不在生效状态。
    /// </summary>
    private bool RefreshOnce()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return false;

        //统计场上果类株数
        int fruitCount = 0;
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (IsFruit(p)) fruitCount++;
            }
        }

        int target = fruitCount * CoinBonusPerFruit;

        //把每株场上植物的层数调整到目标值（Add/Remove 内部会刷 UI 并检查成熟）
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                int have = p.buffs.GetStack(BuffType.GlowingFruitGain, this);
                if (have == target) continue;

                p.buffs.Add(BuffType.GlowingFruitGain, this, target - have);
            }
        }

        return true;
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
