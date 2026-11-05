using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 孕生草：草类，蓝色品质，售价12，成长值3，金币值4<br/>
/// 场上每新出现一株其他植物（种下/繁殖/变形等，<b>不限流派</b>），自身生长 1 次，
/// 并随机让另一株<b>草类</b>植物（不含自己、不含刚出现的那株）生长 1 次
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
        $"成熟时获得{coin}金币。场上出现一株其他植物时，自身生长{GrowTimes}次，并随机让另一株草类植物生长{GrowTimes}次。";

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
    /// 有新植物出现：让自己 + 随机一株其他草类各生长一次<br/>
    /// ⚠ <b>触发不要求流派</b>：任何植物生成/种下都会触发（用户 2026-11-01 确认）；
    /// 只有「被催长的那一株」仍然限草类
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

            //2) 随机让另一株草类植物生长（排除自己与刚出现的那株）
            if (UI == null) return;
            GrowRandomOtherGrass(planted);
        }
        finally
        {
            depth--;
        }
    }

    /// <summary>
    /// 随机挑一株「其他草类植物」生长<br/>
    /// 候选排除：自己、刚出现的那株、已死亡（UI == null）的
    /// </summary>
    private void GrowRandomOtherGrass(Plant justPlanted)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁成熟/死亡/种下新植物，直接遍历网格不安全
        List<Plant> candidates = new();
        for (int ny = 0; ny < mp.size; ny++)
        {
            for (int nx = 0; nx < mp.size; nx++)
            {
                Plant p = mp.plants[ny][nx];
                if (p == null || p.UI == null) continue;
                if (p == this || p == justPlanted) continue;
                if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Grass)) continue;

                candidates.Add(p);
            }
        }

        //场上没有别的草类可长
        if (candidates.Count == 0) return;

        Plant pick = candidates[Random.Range(0, candidates.Count)];

        for (int i = 0; i < GrowTimes; i++)
        {
            //前面的生长可能已经把它弄死了
            if (pick == null || pick.UI == null) break;

            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            pick.WaterOnce(WaterSource.None, this);
        }
    }
}
