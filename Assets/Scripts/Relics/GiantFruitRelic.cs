using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 巨大果实：绿色品质，价格15，唯一<br/>
/// <b>果类植物生长值 +1、获取金币数 +2</b><br/>
/// <br/>
/// 光环式，**持续跟随**（与龙宫果一致）：<br/>
/// - 买下时场上已有的果类立即生效；<br/>
/// - 之后新种下/变形成的果类也立即生效（订阅 PlantPlanted）；<br/>
/// - 卖掉遗物全部还原；<br/>
/// - 季风/风滚草换位不影响（果类判定不看位置，所以不订阅 PlantMoved）。<br/>
/// <br/>
/// 实现要点：<br/>
/// - 成长值加 1 是**无上限**的，直接 `growthTime += 1`（不需要像减成长值那样保底）；<br/>
/// - 金币写 `relicCoinBonus`（遗物永久加成，成熟时不清零），并用字典记录**本遗物实际给每株加了多少**，
///   这样和黄金果/发光果/金针菇等同样改 relicCoinBonus 的遗物能安全共存、各自精确撤销；<br/>
/// - `refreshing`/`dirty` 重入保护（加金币可能连锁弄死狗尾草 → 又触发重算）。
/// </summary>
public class GiantFruitRelic : Relic
{
    /// <summary>给果类增加的成长值</summary>
    private const int GrowthBonus = 1;

    /// <summary>给果类增加的金币</summary>
    private const int CoinBonus = 2;

    /// <summary>本遗物给每株植物实际加了多少金币（用于精确撤销）</summary>
    private readonly Dictionary<Plant, int> appliedCoin = new();

    /// <summary>本遗物给每株植物实际加了多少成长值（用于精确撤销）</summary>
    private readonly Dictionary<Plant, int> appliedGrowth = new();

    /// <summary>是否正在重算</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    public GiantFruitRelic() : base(RelicType.GiantFruit, "巨大果实", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"果类植物生长值+{GrowthBonus}、获取金币数+{CoinBonus}。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        appliedCoin.Clear();
        appliedGrowth.Clear();

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);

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
        }

        //卖掉遗物：把加成全部撤掉（已死的植物不用管）
        RestoreAll();
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        //死掉的植物不用还原，直接从记录里移除
        if (e.plant != null)
        {
            appliedCoin.Remove(e.plant);
            appliedGrowth.Remove(e.plant);
        }

        Refresh();
    }

    /// <summary>
    /// 撤掉全部加成（含已经不再是果类的植物）
    /// </summary>
    private void RestoreAll()
    {
        //先快照：减金币可能连锁弄死狗尾草（Destroy 会把 UI 置空）
        List<Plant> keys = new(appliedCoin.Keys);

        foreach (Plant p in keys)
        {
            if (p == null || p.UI == null) continue;

            if (appliedCoin.TryGetValue(p, out int c) && c > 0) p.relicCoinBonus -= c;
            if (appliedGrowth.TryGetValue(p, out int g) && g > 0) p.growthTime -= g;

            p.UI?.UpdateInfos();   //可能已经被金币变化连锁弄死了
        }

        appliedCoin.Clear();
        appliedGrowth.Clear();
    }

    /// <summary>
    /// 重算全场果类加成（可反复调用，结果始终与当前场地一致）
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
                RefreshOnce();
            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }
    }

    private void RefreshOnce()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 当前应该是果类的植物
        HashSet<Plant> should = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.SpecialNames == null) continue;
                if (!p.SpecialNames.Contains(SpecialName.Fruit)) continue;

                should.Add(p);
            }
        }

        //2) 已经死了 / 不再是果类的：撤销
        //合并两张表的键，避免只处理了一边
        HashSet<Plant> tracked = new(appliedCoin.Keys);
        foreach (var k in appliedGrowth.Keys) tracked.Add(k);

        foreach (Plant p in tracked)
        {
            if (p == null)
            {
                appliedCoin.Remove(p);
                appliedGrowth.Remove(p);
                continue;
            }

            //死了：只清记录
            if (p.UI == null)
            {
                appliedCoin.Remove(p);
                appliedGrowth.Remove(p);
                continue;
            }

            if (should.Contains(p)) continue;

            if (appliedCoin.TryGetValue(p, out int c) && c > 0) p.relicCoinBonus -= c;
            if (appliedGrowth.TryGetValue(p, out int g) && g > 0) p.growthTime -= g;

            appliedCoin.Remove(p);
            appliedGrowth.Remove(p);

            p.UI?.UpdateInfos();
        }

        //3) 果类里还没加过的：加上
        foreach (Plant p in should)
        {
            if (p == null || p.UI == null) continue;

            bool changed = false;

            if (!appliedCoin.TryGetValue(p, out int haveCoin) || haveCoin < CoinBonus)
            {
                p.relicCoinBonus += CoinBonus - haveCoin;
                appliedCoin[p] = CoinBonus;
                changed = true;
            }

            if (!appliedGrowth.TryGetValue(p, out int haveGrowth) || haveGrowth < GrowthBonus)
            {
                p.growthTime += GrowthBonus - haveGrowth;
                appliedGrowth[p] = GrowthBonus;
                changed = true;
            }

            if (changed) p.UI?.UpdateInfos();   //可能已经被连锁弄死了
        }
    }
}
