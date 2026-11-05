using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 糖心果：果类，绿色品质，售价5，成长值3，金币值2<br/>
/// 场上其他果类植物成熟时，自己生长一次（糖心果成熟不会让糖心果生长）
/// </summary>
public class SugarHeartFruitPlant : Plant
{
    public SugarHeartFruitPlant() : base(name: "糖心果", PlantType.SugarHeartFruit, growthTime: 3, coin: 2, price: 5, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。场上其他果类植物成熟时，自己生长一次（糖心果除外）。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnFruitMaturing);
    }

    public override void Destroy()
    {
        //先解绑再 base.Destroy()：否则自己成熟时会把「自己成熟」当成触发条件
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnFruitMaturing);
        base.Destroy();
    }

    /// <summary>
    /// 有果类植物成熟：自己生长一次
    /// </summary>
    private void OnFruitMaturing(PlantMaturingEventArgs e)
    {
        //自己可能在连锁里已经被铲掉了
        if (UI == null) return;

        Plant matured = e.plant;
        if (matured == null || matured == this) return;
        if (!IsFruit(matured)) return;

        //糖心果成熟不会让糖心果生长，否则两株糖心果会来回互相催生
        if (matured.type == PlantType.SugarHeartFruit) return;

        //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
        WaterOnce(WaterSource.None);
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
