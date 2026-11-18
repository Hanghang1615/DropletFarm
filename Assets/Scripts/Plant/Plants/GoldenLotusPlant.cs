using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 盼金莲：金色品质，无流派，售价40，成长值5，金币值4<br/>
/// <list type="bullet">
/// <item><b>成熟时</b>：让场上**随机一株「还没有受过盼金莲增益」的植物**获取金币数**永久×3**
/// （走 <see cref="BuffType.GoldenLotusGain"/>：按目标当前金币值加 2 倍层数）。</item>
/// <item><b>一株目标整局只能被翻一次</b>：已经有该增益的植物会被排除，收益不再叠加。</item>
/// <item>场上没有合格目标（全都被翻过 / 没有别的植物）：本次成熟什么都不额外发生（金币照拿）。</item>
/// <item>已取消「当天未成熟则死亡」的限制（用户 2026-11-16）。</item>
/// </list>
/// </summary>
public class GoldenLotusPlant : Plant
{
    /// <summary>金币倍数（×3）</summary>
    private const int CoinMultiplier = 3;

    public GoldenLotusPlant() : base(name: "盼金莲", PlantType.GoldenLotus, growthTime: 5, coin: 4, price: 40, rarity: Rarity.Golden)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description =>
        $"成熟时获得{coin}金币。每次成熟使场上随机1株未受过此效果的其他植物金币值永久×{CoinMultiplier}。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnSelfMaturing);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnSelfMaturing);

        base.Destroy();
    }

    /// <summary>
    /// 自己成熟：让随机一株「还没有盼金莲增益」的植物金币×3
    /// </summary>
    private void OnSelfMaturing(PlantMaturingEventArgs e)
    {
        if (UI == null) return;
        if (e.plant != this) return;    //只响应自己的成熟

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //收集「其他存活且没被翻过」的植物（先快照，加成可能连锁引发变化）
        List<Plant> others = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p == this) continue;

                //已经有盼金莲增益的：整局不再重复受益（不分来源，多株盼金莲也不能重复翻）
                if (p.buffs != null && p.buffs.GetStack(BuffType.GoldenLotusGain) > 0) continue;

                others.Add(p);
            }
        }

        //没有合格目标：本次成熟什么都不额外发生
        if (others.Count == 0) return;

        Plant target = others[Random.Range(0, others.Count)];

        //永久×3：加「当前金币值 ×(CoinMultiplier-1)」的层数 → 总值变成 3 倍
        //用 long 算再夹一下，避免无尽模式里把 int 撑到溢出
        int current = target.coin.Value();
        if (current <= 0) return;   //目标金币为 0：翻倍数没有意义

        int add = (int)System.Math.Min((long)current * (CoinMultiplier - 1), int.MaxValue / 8);
        if (add <= 0) return;

        //Add 内部会刷 UI，并按新成长值检查「水够就成熟」
        target.buffs.Add(BuffType.GoldenLotusGain, this, add);
    }
}
