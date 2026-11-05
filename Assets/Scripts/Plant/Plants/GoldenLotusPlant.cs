using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 盼金莲：金色品质，无流派，售价45，成长值10，金币值5<br/>
/// <list type="bullet">
/// <item><b>每天第一次成熟时</b>：让场上**随机另一株**植物的获取金币数**翻倍**（永久，走 <see cref="BuffType.GoldenLotusGain"/>：按目标当前金币值加等量层数）。</item>
/// <item><b>每天结束时若当天没成熟过则死亡</b>（刚种下的当天也照此判定，不豁免）。</item>
/// <item>第 1 次成熟时场上没有其他植物：跳过翻倍，其它一切正常（仍然算「今天已成熟过」，不会当天枯死）。</item>
/// </list>
/// </summary>
public class GoldenLotusPlant : Plant
{
    /// <summary>
    /// 当天是否已经成熟过（用来判断「第 1 次成熟」与「当天结束时是否要死」）
    /// </summary>
    private bool maturedToday;

    public GoldenLotusPlant() : base(name: "盼金莲", PlantType.GoldenLotus, growthTime: 10, coin: 5, price: 45, rarity: Rarity.Golden)
    {
        //无流派：不加任何 SpecialName
    }

    public override string Description =>
        $"成熟时获得{coin}金币。每天第一次成熟时，使场上随机另一株植物获取金币数永久翻倍。每天结束时若当天未成熟过则死亡。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnSelfMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    public override void Destroy()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnSelfMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);

        base.Destroy();
    }

    /// <summary>新的一天：重置「今天还没成熟过」</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        maturedToday = false;
    }

    /// <summary>一天结束：当天一次都没成熟过就死亡</summary>
    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        if (UI == null) return;
        if (maturedToday) return;

        //走标准移除流程：叶子伞替死、免死之类的规则都会照常生效
        MainPlaying.Instance.RemovePlant(this);
    }

    /// <summary>
    /// 自己成熟：当天第一次成熟时，让场上随机另一株植物获取金币数翻倍
    /// </summary>
    private void OnSelfMaturing(PlantMaturingEventArgs e)
    {
        if (UI == null) return;
        if (e.plant != this) return;    //只响应自己的成熟
        if (maturedToday) return;       //当天已经触发过了

        //先置标记：下面可能连锁触发别的成熟/死亡
        maturedToday = true;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //收集其他存活植物（先快照，翻倍可能连锁引发变化）
        List<Plant> others = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p == this) continue;

                others.Add(p);
            }
        }

        //场上没有其他植物：跳过翻倍，其它一切正常
        if (others.Count == 0) return;

        Plant target = others[Random.Range(0, others.Count)];

        //永久翻倍：给目标加「等同于它当前金币值」的层数 → 总值变 2 倍
        //用 long 算再夹一下，避免无尽模式里反复翻倍把 int 撑到溢出
        int add = (int)System.Math.Min((long)target.coin.Value(), int.MaxValue / 8);
        if (add <= 0) return;   //目标金币为 0：翻倍没有意义

        //Add 内部会刷 UI，并按新成长值检查「水够就成熟」
        target.buffs.Add(BuffType.GoldenLotusGain, this, add);
    }
}
