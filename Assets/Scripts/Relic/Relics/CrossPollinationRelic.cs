using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 异果授粉：绿色品质，价格15，唯一<br/>
/// 场上每新增一种之前没有的果类品种，立刻让全部果类植物生长两次<br/>
/// <br/>
/// 细节（按需求确定）：<br/>
/// - **每个品种整局只触发一次**：买下遗物时就把「当时已经在场上的果类品种」记为已出现；<br/>
/// - 买下之前已经种下的果类不会触发；之后把同品种铲掉再种也不会触发；<br/>
/// - 触发时生长的是**场上其他果类**，不包含刚刚新出现的那一株。
/// </summary>
public class CrossPollinationRelic : Relic
{
    /// <summary>
    /// 触发时每株果类生长的次数
    /// </summary>
    private const int GrowTimes = 2;

    /// <summary>
    /// 已经出现过（被记过账）的果类品种
    /// </summary>
    private readonly HashSet<PlantType> seenTypes = new();

    public CrossPollinationRelic() : base(RelicType.CrossPollination, "异果授粉", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"场上每新增一种之前没有的果类品种，立刻让全部果类植物生长{GrowTimes}次。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        //买下时就已在场的果类品种，全部记为「已出现过」→ 之后不会再因为这些品种触发
        seenTypes.Clear();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (!IsFruit(p)) continue;

                seenTypes.Add(p.type);
            }
        }

        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        seenTypes.Clear();
    }

    /// <summary>
    /// 有新植物出现（购买、灾难生成、变形、原地替换都会发这个事件）
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant planted = e.plant;
        if (planted == null || planted.UI == null) return;
        if (!IsFruit(planted)) return;

        //这个品种以前出现过（含买下遗物前就有的）→ 不再触发
        if (!seenTypes.Add(planted.type)) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁引发成熟/死亡/变形，直接遍历网格不安全
        List<Plant> targets = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p == planted) continue;    //不包含刚出现的那一株
                if (!IsFruit(p)) continue;

                targets.Add(p);
            }
        }

        foreach (Plant p in targets)
        {
            for (int i = 0; i < GrowTimes; i++)
            {
                //前面的生长可能已经把它弄死了
                if (p == null || p.UI == null) break;

                //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
                p.WaterOnce(WaterSource.None, this);
            }
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
