using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 神秘金：金色品质，价格50，非唯一<br/>
/// <b>此遗物被回收时，随机 2 个空地变为随机金色品质植物</b><br/>
/// <br/>
/// 细节（用户确认）：<br/>
/// - 空地不足 2 个时**有多少变多少**（1 个就变 1 个，0 个就什么都不发生）。<br/>
/// - 「金色植物」= 所有 `rarity == Rarity.Golden` 的植物类型（幽灵甜莓、伞菇、雨菇、火焰花、金银花、
///   死亡草、吸魂草、蛋黄果、龙宫果等）。<br/>
/// - 走 <see cref="MainPlaying.PlantAt"/> 种下，会发布「种下」事件 →
///   黄金草 / 金针菇 / 茁壮成长 / 出生证明 等遗物都会正常响应。<br/>
/// - 真正生效放在 <see cref="Deactivate"/>（`MainPlaying.SellRelic` 会在清格子**之前**调它）。<br/>
/// - <b>回收不返还金币</b>（用户 2026-11-01 要求），收益只有金色植物本身。
/// </summary>
public class MysteryGoldRelic : Relic
{
    /// <summary>回收时变成金色植物的空地数量</summary>
    private const int SpawnCount = 2;

    /// <summary>所有金色品质的植物类型（懒加载缓存，避免每次回收都 new 五十多个实例）</summary>
    private static List<PlantType> goldenTypes;

    public MysteryGoldRelic() : base(RelicType.MysteryGold, "神秘金", 50, Rarity.Golden)
    {

    }

    public override string Description =>
        $"此遗物被回收时随机{SpawnCount}个空地变为随机金色植物。";

    /// <summary>回收不返还金币，只变金色植物</summary>
    public override int SellPrice => 0;

    /// <summary>
    /// 回收确认面板里显示实际收益，而不是「0¥」
    /// （与洒水壶的「6水」同一套口径）
    /// </summary>
    public override string SellRewardText => $"{SpawnCount}株金色植物";

    /// <summary>
    /// 本遗物的收益是「被回收时变成金色植物」，描述里已写明，
    /// 商店 / 遗物栏的 Tooltip 不再额外标一行回收价（用户要求）
    /// </summary>
    public override bool ShowSellPriceInTooltip => false;

    public override void Activate()
    {
        //平时没有任何效果：只在被回收时触发（见 Deactivate）
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 收集空地坐标（先快照，种下植物会改变网格）
        List<(int x, int y)> empty = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) empty.Add((x, y));
            }
        }

        if (empty.Count == 0) return;

        //2) 按需取：有多少变多少
        int spawn = Mathf.Min(SpawnCount, empty.Count);

        List<PlantType> pool = GetGoldenTypes();
        if (pool == null || pool.Count == 0) return;

        for (int i = 0; i < spawn; i++)
        {
            //每次随机挑一个空地再移除，保证不重复
            int index = Random.Range(0, empty.Count);
            var (px, py) = empty[index];
            empty.RemoveAt(index);

            PlantType type = pool[Random.Range(0, pool.Count)];
            Plant newPlant = PlantFactory.Instance.GetPlant(type);

            mp.PlantAt(newPlant, px, py);
        }

        mp.UpdateUIs();
    }

    /// <summary>
    /// 取全部金色品质植物类型（只算一次）
    /// </summary>
    private static List<PlantType> GetGoldenTypes()
    {
        if (goldenTypes != null) return goldenTypes;

        goldenTypes = new List<PlantType>();

        foreach (PlantType t in System.Enum.GetValues(typeof(PlantType)))
        {
            Plant temp = PlantFactory.Instance.GetPlant(t);
            if (temp == null) continue;
            if (temp.rarity != Rarity.Golden) continue;

            goldenTypes.Add(t);
        }

        return goldenTypes;
    }
}
