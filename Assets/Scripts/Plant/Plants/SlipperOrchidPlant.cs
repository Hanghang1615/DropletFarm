using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 兜兰：兰类，绿色品质，售价8，成长值2，金币值3<br/>
/// <b>成熟时，随机 1 株「其他兰类」植物获得 3 层娇贵</b><br/>
/// <br/>
/// 细节：<br/>
/// - 只挑<b>兰类</b>（带 <see cref="SpecialName.Orchid"/> 标签），且排除自己。<br/>
/// - 场上没有其他兰类时不产生任何效果（自己的娇贵由别的兜兰来给）。<br/>
/// - 娇贵是「普通浇水 75% / 滋养浇水 10% 掉 1 层」的累赘，本身没有数值效果。
/// </summary>
public class SlipperOrchidPlant : Plant
{
    /// <summary>每次成熟给几层娇贵</summary>
    private const int DelicateLayers = 3;

    public SlipperOrchidPlant() : base(name: "兜兰", PlantType.SlipperOrchid, growthTime: 2, coin: 3, price: 8)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，随机1株其他兰类植物获得{DelicateLayers}层娇贵。";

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

        var mp = MainPlaying.Instance;

        if (mp != null && mp.plants != null)
        {
            //收集「其他兰类」并快照
            List<Plant> orchids = new();

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p == null || p.UI == null || p.SpecialNames == null) continue;
                    if (p == this) continue;
                    if (!p.SpecialNames.Contains(SpecialName.Orchid)) continue;

                    orchids.Add(p);
                }
            }

            if (orchids.Count > 0)
            {
                Plant target = orchids[Random.Range(0, orchids.Count)];
                target.buffs.Add(BuffType.Delicate, null, DelicateLayers);
            }
        }

        PlantMaturingEventArgs e = new() { plant = this };
        mp?.eventAggregator.Publish(ref e);
    }
}
