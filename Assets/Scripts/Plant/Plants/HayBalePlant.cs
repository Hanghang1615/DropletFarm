using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 干草捆：草类，蓝色品质，价格15，成长值3，金币值5<br/>
/// 每次成熟后假死一次（发布一次植物死亡事件，但自己不会消失）
/// </summary>
public class HayBalePlant : Plant
{
    public HayBalePlant() : base(name: "干草捆", PlantType.HayBale, growthTime: 3, coin: 5, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{Coin}金币，并假死一次（视为死亡一次，但不会真的消失）。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        //base 会：MatureCount++、发钱、清空水与临时加成、发布成熟事件
        base.Maturing();

        //成熟事件里的订阅者可能已经把干草捆弄没了，那就没必要再假死一次
        if (UI == null) return;

        //假死：让所有「有植物死了」的订阅者（死亡草、吸魂草、小草回收站等）照常触发，但自己保留
        FakeDeath();
    }
}
