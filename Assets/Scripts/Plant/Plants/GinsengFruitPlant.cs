using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 人参果：果类，蓝色品质，售价15，成长值6，金币值5<br/>
/// 每天第一次成熟时，周围 8 格所有果类植物的获取金币数永久 +1
/// </summary>
public class GinsengFruitPlant : Plant
{
    /// <summary>
    /// 第一次成熟时给周围果类加的永久金币值
    /// </summary>
    private const int CoinBonus = 1;

    /// <summary>
    /// 当天是否已经成熟过
    /// </summary>
    private bool maturedToday;

    public GinsengFruitPlant() : base(name: "人参果", PlantType.GinsengFruit, growthTime: 6, coin: 5, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。每天第一次成熟时，周围8格所有果类植物获取金币数永久+{CoinBonus}。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantMaturingEventArgs>(OnSelfMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Destroy()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantMaturingEventArgs>(OnSelfMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        base.Destroy();
    }

    /// <summary>
    /// 自己成熟：当天第一次成熟时，给周围8格的果类植物永久 +1 金币值
    /// </summary>
    private void OnSelfMaturing(PlantMaturingEventArgs e)
    {
        if (UI == null) return;
        if (e.plant != this) return;    //只响应自己的成熟

        if (maturedToday) return;       //当天已经触发过了
        maturedToday = true;

        //先快照：可能连锁引发别人的成熟/死亡
        List<Plant> neighbors = Get8Neighbors();
        if (neighbors == null || neighbors.Count == 0) return;

        List<Plant> targets = new();
        for (int i = 0; i < neighbors.Count; i++)
        {
            Plant p = neighbors[i];
            if (p == null || p.UI == null) continue;
            if (!IsFruit(p)) continue;

            targets.Add(p);
        }

        foreach (Plant p in targets)
        {
            if (p == null || p.UI == null) continue;

            //永久加成（Add 内部会刷 UI，并按新成长值检查「水够就成熟」）
            p.buffs.Add(BuffType.GinsengFruitGain, this, CoinBonus);
        }
    }

    /// <summary>
    /// 新的一天：重置「当天是否成熟过」
    /// </summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs e)
    {
        if (UI == null) return;
        maturedToday = false;
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
