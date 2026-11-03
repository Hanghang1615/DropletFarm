using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 金针菇：金色品质，价格50，唯一<br/>
/// <b>蘑菇类植物四周（上下左右 4 格）的植物获取金币数 +1</b><br/>
/// <br/>
/// 细节：<br/>
/// - **可叠加**：一株植物上下左右挨着 N 个蘑菇，就 +N（最多 +4）。<br/>
/// - 蘑菇自己也吃：蘑菇旁边有别的蘑菇同样 +1。<br/>
/// - 「花草菇果」带蘑菇标签，也算蘑菇。<br/>
/// - 实时重算：种植 / 死亡 / 季风移动 都会立刻重算（订阅三个事件）。<br/>
/// - 加成写 `relicCoinBonus`（遗物永久加成，成熟时不清零），<br/>
///   并用字典记录**本遗物实际给每株加了多少**，重算时按差值增减 → 和黄金草 / 发光果等改同一字段的遗物能安全共存、各自精确撤销。
/// </summary>
public class EnokiMushroomRelic : Relic
{
    /// <summary>
    /// 每个相邻蘑菇给植物增加的金币数
    /// </summary>
    private const int CoinBonusPerMushroom = 1;

    /// <summary>本遗物给每株植物实际加了多少钱（用于精确增减）</summary>
    private readonly Dictionary<Plant, int> applied = new();

    /// <summary>是否正在重算（改金币可能连锁弄死狗尾草等植物，进而再次请求重算）</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    public EnokiMushroomRelic() : base(RelicType.EnokiMushroom, "金针菇", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description =>
        $"蘑菇类植物四周的植物获取金币数+{CoinBonusPerMushroom}（挨着几个蘑菇就加几）。";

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
        //死掉的植物不用还原，直接从记录里移除
        if (e.plant != null) applied.Remove(e.plant);

        //死掉一株蘑菇会让周围少 1 点加成，需要重算
        Refresh();
    }

    /// <summary>
    /// 重算全场加成（带重入保护，迭代到稳定而不是递归）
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

        //1) 算出每株「现在应该加多少」
        Dictionary<Plant, int> should = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                should[p] = CountAdjacentMushrooms(x, y) * CoinBonusPerMushroom;
            }
        }

        //2) 已死/已离场的植物：从记录里清掉（不还原）
        List<Plant> gone = null;
        foreach (var kv in applied)
        {
            if (kv.Key == null || kv.Key.UI == null)
            {
                gone ??= new List<Plant>();
                gone.Add(kv.Key);
            }
        }
        if (gone != null)
        {
            foreach (Plant p in gone) applied.Remove(p);
        }

        //3) 按差值调整
        foreach (var kv in should)
        {
            Plant p = kv.Key;
            int want = kv.Value;
            int have = applied.TryGetValue(p, out int v) ? v : 0;

            if (want == have) continue;

            //relicCoinBonus 的 setter 自带保底 0，加减都安全
            p.relicCoinBonus += want - have;
            applied[p] = want;

            p.UI?.UpdateInfos();
        }
    }

    /// <summary>
    /// 数某格上下左右 4 格里有几株蘑菇
    /// </summary>
    private static int CountAdjacentMushrooms(int x, int y)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return 0;

        int size = mp.size;
        int n = 0;

        if (y > 0 && IsMushroom(x, y - 1)) n++;
        if (y < size - 1 && IsMushroom(x, y + 1)) n++;
        if (x > 0 && IsMushroom(x - 1, y)) n++;
        if (x < size - 1 && IsMushroom(x + 1, y)) n++;

        return n;
    }

    private static bool IsMushroom(int x, int y)
    {
        Plant p = MainPlaying.Instance.plants[y][x];
        return p != null && p.UI != null && p.IsMushroom;
    }
}
