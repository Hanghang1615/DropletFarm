using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 开心小花：金色品质，价格50，唯一<br/>
/// <b>每株花类植物每天第一次<b>成长</b>时，其获取的金币值 +1</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「成长」= <see cref="PlantGrewEventArgs"/>（生长成功时发布），**不是成熟**。<br/>
///   改之前是「每天第一次成熟时」，一株花一天最多只能吃到 1 次；
///   现在**每株花各自**每天第一次成长就 +1（10 株花 = 每天 +10）。<br/>
/// - 每株**每天只触发一次**：用 <see cref="grantedToday"/> 记账，<see cref="BeforeOneDayStartEventArgs"/> 时清空。<br/>
/// - 加成走 <see cref="BuffType.HappyFlowerGain"/>（来源 = 本遗物），卖遗物会回退。<br/>
/// - 花类判定用 `SpecialNames.Contains(SpecialName.Flower)`，所以「花之痴迷」「我全都要」
///   让其它植物获得花类标签时同样生效。<br/>
/// - 植物死亡时从记录里移除，避免残留引用。
/// </summary>
public class HappyFlowerRelic : Relic
{
    /// <summary>
    /// 每次加成增加的金币值
    /// </summary>
    private const int CoinBonus = 1;

    /// <summary>
    /// 今天已经吃过加成的花（每株每天只给一次）
    /// </summary>
    private readonly HashSet<Plant> grantedToday = new();

    public HappyFlowerRelic() : base(RelicType.HappyFlower, "开心小花", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"每株花类植物每天第一次成长时，其获取的金币值加{CoinBonus}。";

    public override void Activate()
    {
        grantedToday.Clear();

        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantGrewEventArgs>(OnPlantGrew);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
    }

    public override void Deactivate()
    {
        //只解绑回调；已经加上的 Buff 由卖遗物的统一流程 RemoveAllFrom 撤销
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantGrewEventArgs>(OnPlantGrew);
        agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        grantedToday.Clear();
    }

    /// <summary>新的一天：所有花重新获得一次加成机会</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs e)
    {
        grantedToday.Clear();
    }

    /// <summary>死掉的植物不用再记账，清掉避免残留引用</summary>
    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        if (e.plant != null) grantedToday.Remove(e.plant);
    }

    /// <summary>
    /// 植物成长：花类当天第一次成长则永久 +1 金币值
    /// </summary>
    private void OnPlantGrew(PlantGrewEventArgs e)
    {
        Plant plant = e.plant;
        if (plant == null || plant.UI == null) return;

        if (plant.SpecialNames == null || !plant.SpecialNames.Contains(SpecialName.Flower)) return;

        //今天已经吃过就不再给（Add 返回 false 表示已存在）
        if (!grantedToday.Add(plant)) return;

        //走 Buff（来源 = 本遗物）：卖出遗物时会自动撤销
        plant.buffs.Add(BuffType.HappyFlowerGain, this, CoinBonus);
    }
}

