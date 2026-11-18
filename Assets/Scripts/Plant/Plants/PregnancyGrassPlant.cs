using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 孕生草：草类，蓝色品质，售价12，成长值3，金币值4<br/>
/// 场上每新出现一株其他植物（种下/繁殖/变形等，<b>不限流派</b>），
/// 自身和<b>四周（上下左右 4 格）的草类植物</b>各生长 1 次
/// </summary>
public class PregnancyGrassPlant : Plant
{
    /// <summary>每次触发的生长次数</summary>
    private const int GrowTimes = 1;

    /// <summary>
    /// 连锁深度上限：野草成熟会种下新野草 → 又触发本回调，所以必须限深<br/>
    /// 场地只有 16 格，正常连锁远达不到这个值
    /// </summary>
    private const int MaxDepth = 8;

    /// <summary>当前连锁深度</summary>
    private int depth;

    public PregnancyGrassPlant() : base(name: "孕生草", PlantType.PregnancyGrass, growthTime: 3, coin: 4, price: 12, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description =>
        $"成熟时获得{coin}金币。场上出现1株其他植物时，自身和四周草类植物各生长{GrowTimes}次。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        base.Destroy();
    }

    /// <summary>
    /// 有新植物出现：让自己 + 四周草类植物各生长一次<br/>
    /// ⚠ <b>触发不要求流派</b>：任何植物生成/种下都会触发（用户 2026-11-01 确认）；
    /// 只有「被催长的邻居」仍然限草类
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant planted = e.plant;

        //自己被种下不算
        if (planted == null || planted == this) return;

        //自己可能已经在同一批连锁里被铲掉了
        if (UI == null) return;

        if (depth >= MaxDepth) return;
        depth++;
        try
        {
            //1) 自身生长
            for (int i = 0; i < GrowTimes; i++)
            {
                if (UI == null) return;
                WaterOnce(WaterSource.None);
            }

            //2) 四周（上下左右 4 格）的草类植物各生长
            if (UI == null) return;
            Grow4NeighborGrass();
        }
        finally
        {
            depth--;
        }
    }

    /// <summary>
    /// 让上下左右 4 格里所有草类植物各生长<br/>
    /// 必须先快照：生长会连锁成熟/死亡/种下新植物
    /// </summary>
    private void Grow4NeighborGrass()
    {
        List<Plant> neighbors = Get4Neighbors();
        if (neighbors == null || neighbors.Count == 0) return;

        List<Plant> targets = new();
        for (int i = 0; i < neighbors.Count; i++)
        {
            Plant p = neighbors[i];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Grass)) continue;

            targets.Add(p);
        }

        foreach (Plant p in targets)
        {
            //前面的生长可能已经把它弄死了
            if (p == null || p.UI == null) continue;

            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            p.WaterOnce(WaterSource.None, this);
        }
    }
}
