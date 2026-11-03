using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 发光果：金色品质，价格50<br/>
/// 场上每有一株果类植物，所有植物（含非果类）获取金币数 +1<br/>
/// <br/>
/// 例：场上有 3 株果类 → 场上全部 16 株植物各 +3 金币<br/>
/// 果类数量变化时（种植、死亡、移动、变形）实时重算。<br/>
/// <br/>
/// 加成写 `relicCoinBonus`（遗物提供的永久加成，成熟时不会被清零），<br/>
/// 并用 Dictionary 记录**本遗物实际给每株加了多少**，重算时按差值增减，
/// 这样和「黄金草」这类同样改 relicCoinBonus 的遗物可以安全共存、各自精确撤销。
/// </summary>
public class GlowingFruitRelic : Relic
{
    /// <summary>
    /// 每株果类给所有植物提供的金币加成
    /// </summary>
    private const int CoinBonusPerFruit = 1;

    /// <summary>
    /// 本遗物给每株植物实际加了多少钱（用于精确增减）
    /// </summary>
    private readonly Dictionary<Plant, int> applied = new();

    /// <summary>
    /// 是否正在重算（金币变化可能连锁触发植物死亡，进而再次请求重算）
    /// </summary>
    private bool refreshing;

    /// <summary>
    /// 重算期间场地又变了：本轮结束后再算一次
    /// </summary>
    private bool dirty;

    public GlowingFruitRelic() : base(RelicType.GlowingFruit, "发光果", 50, Rarity.Golden)
    {

    }

    public override string Description => $"场上每有一株果类植物，所有植物获取金币数+{CoinBonusPerFruit}。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        applied.Clear();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnMoved);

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
        }

        //卖掉遗物：把加成全部撤掉（已死的植物不用管）
        //注意：先快照成 List。减金币可能让「狗尾草」金币归 0 而当场枯死（RemovePlant → Destroy → UI 置空），
        //所以后面刷新 UI 必须用 ?.，否则就是空引用
        List<Plant> keys = new(applied.Keys);

        foreach (Plant p in keys)
        {
            if (p == null || p.UI == null) continue;
            if (!applied.TryGetValue(p, out int value)) continue;

            p.relicCoinBonus -= value;
            p.UI?.UpdateInfos();      //可能已经被上面那行连锁弄死了
        }
        applied.Clear();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物不用还原，直接从记录里移除，避免残留引用
        if (e.plant != null) applied.Remove(e.plant);

        //死掉一株果类会减少加成，需要重算
        Refresh();
    }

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

        //统计场上果类株数，同时收集全场植物
        int fruitCount = 0;
        List<Plant> allPlants = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                allPlants.Add(p);
                if (IsFruit(p)) fruitCount++;
            }
        }

        int target = fruitCount * CoinBonusPerFruit;

        //1) 清掉记录里已经不在场上的植物（死了的不用还原）
        List<Plant> toRemove = new();
        foreach (var kv in applied)
        {
            Plant p = kv.Key;
            if (p == null || p.UI == null) toRemove.Add(p);
        }
        foreach (Plant p in toRemove) applied.Remove(p);

        //2) 把每株场上植物的加成调整到目标值
        foreach (Plant p in allPlants)
        {
            //上一株的加成变化可能连锁把它弄死了（如狗尾草金币归零枯死）
            if (p == null || p.UI == null) continue;

            int current = applied.TryGetValue(p, out int v) ? v : 0;
            int delta = target - current;
            if (delta == 0) continue;

            applied[p] = target;

            //relicCoinBonus 的 setter 自带 0 保底，减少也不会变负数
            p.relicCoinBonus += delta;
            p.UI?.UpdateInfos();
        }

        return true;
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
