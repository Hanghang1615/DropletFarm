using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 春兰：兰类，绿色品质，售价5，成长值2，金币值2<br/>
/// <b>成熟时，自身获得 1 层滋养，场上随机 1 株「其他」植物获得 1 层滋养</b><br/>
/// <br/>
/// 细节：<br/>
/// - 随机范围是<b>全场、排除自己</b>（场上只有自己时就只给自己 1 层）。<br/>
/// - 滋养层数在<b>每天开始时</b>逐层兑现成「浇一次水」（见 <see cref="NutrientBuff"/>）。<br/>
/// - 滋养是挂在接收者身上的状态，来源传 <c>null</c>：春兰死了已发出的滋养也不会消失。
/// </summary>
public class SpringOrchidPlant : Plant
{
    /// <summary>每次成熟给自身几层滋养</summary>
    private const int SelfNutrientLayers = 1;

    /// <summary>每次成熟给随机其他植物几层滋养</summary>
    private const int OtherNutrientLayers = 1;

    public SpringOrchidPlant() : base(name: "春兰", PlantType.SpringOrchid, growthTime: 2, coin: 2, price: 5)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，自身获得{SelfNutrientLayers}层滋养，场上随机1个其他植物获得{OtherNutrientLayers}层滋养。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;
        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        //1) 自己 +1 层滋养
        buffs.Add(BuffType.Nutrient, null, SelfNutrientLayers);

        //2) 场上随机 1 株「其他」植物 +1 层滋养
        var mp = MainPlaying.Instance;
        if (mp != null && mp.plants != null)
        {
            //先快照：加 Buff 本身不会改场地，但保持与其它植物一致的写法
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

            if (others.Count > 0)
            {
                Plant target = others[Random.Range(0, others.Count)];
                target.buffs.Add(BuffType.Nutrient, null, OtherNutrientLayers);
            }
        }

        PlantMaturingEventArgs e = new() { plant = this };
        mp?.eventAggregator.Publish(ref e);
    }
}
