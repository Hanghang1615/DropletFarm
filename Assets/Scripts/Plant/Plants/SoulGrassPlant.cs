using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 吸魂草：草类，金色品质，价格35，成长值8，金币值8<br/>
/// 场上任意草类植物死亡时立即成熟一次；场上出现新的草类植物时自己生长1次
/// </summary>
public class SoulGrassPlant : Plant
{
    public SoulGrassPlant() : base(name: "吸魂草", PlantType.SoulGrass, growthTime: 8, coin: 8, price: 35, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{Coin}金币。场上任意草类植物死亡时立即成熟；场上新出现草类植物时生长1次。";

    public override void Summon()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantDeathEventArgs>(OnGrassDeath);
        agg.Subscribe<PlantPlantedEventArgs>(OnGrassPlanted);
    }

    public override void Destroy()
    {
        //先解绑再 base.Destroy()：否则自己死亡会收到自己的死亡事件，进而"立即成熟"一次
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantDeathEventArgs>(OnGrassDeath);
        agg.Unsubscribe<PlantPlantedEventArgs>(OnGrassPlanted);

        base.Destroy();
    }

    /// <summary>
    /// 有草类植物死亡（含假死）：自己立即成熟一次
    /// </summary>
    private void OnGrassDeath(PlantDeathEventArgs e)
    {
        //自己可能在连锁里已经被铲掉了
        if (UI == null) return;

        Plant dead = e.plant;
        if (dead == null || dead == this) return;
        if (!IsGrass(dead)) return;

        //已经到今日成熟上限就不再触发（与 WaterOnce 的判定保持一致）
        if (!HasMatureQuota) return;

        Maturing();
    }

    /// <summary>
    /// 有新草类植物出现（种下/繁殖/变形/原地替换）：自己生长1次
    /// </summary>
    private void OnGrassPlanted(PlantPlantedEventArgs e)
    {
        if (UI == null) return;

        Plant planted = e.plant;
        if (planted == null || planted == this) return;
        if (!IsGrass(planted)) return;

        //不算玩家浇水（不是玩家手动浇出来的），走 WaterOnce 是为了共用「否决 / 30次上限 / 成熟」逻辑
        WaterOnce(false);
    }

    private static bool IsGrass(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Grass);
    }
}
