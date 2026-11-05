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
/// - 加成走 <see cref="BuffType.EnokiMushroomGain"/>（<b>层数 = 相邻蘑菇数</b>，来源 = 本遗物），
///   重算时按 <c>want - have</c> 增减层数，和同样走 Buff 的其它遗物完全隔离。
/// </summary>
public class EnokiMushroomRelic : Relic
{
    /// <summary>
    /// 每个相邻蘑菇给植物增加的层数（1 层 = +1 金币）
    /// </summary>
    private const int CoinBonusPerMushroom = 1;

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

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<PlantMovedEventArgs>(OnMoved);
        //流派标签变了（「我全都要」补/撤蘑菇标签）也要重算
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

        //卖掉遗物：撤销本遗物施加的全部加成（已死的植物不用管，销毁时会自己清空）
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnMoved(PlantMovedEventArgs e) => Refresh();

    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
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

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                //目标层数 = 相邻蘑菇数；按差值增减，Add/Remove 内部会刷新 UI 并检查成熟
                int want = CountAdjacentMushrooms(x, y) * CoinBonusPerMushroom;
                int have = p.buffs.GetStack(BuffType.EnokiMushroomGain, this);

                if (want == have) continue;

                p.buffs.Add(BuffType.EnokiMushroomGain, this, want - have);
            }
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
