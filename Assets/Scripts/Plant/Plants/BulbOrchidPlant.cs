using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 贝母兰：兰类，蓝色品质，售价15，成长值3，金币值4<br/>
/// <b>成熟时，自身与上下左右斜角 8 格的所有植物各获得 1 层滋养与 1 层娇贵</b><br/>
/// <br/>
/// 细节：<br/>
/// - 先给滋养再给娇贵（同一株身上两者互不影响）。<br/>
/// - 滋养 / 娇贵都是「挂在接收者身上的状态」，来源传 <c>null</c>：贝母兰死了已发出的也不会消失。
/// </summary>
public class BulbOrchidPlant : Plant
{
    /// <summary>每次成熟给每株几层滋养</summary>
    private const int NutrientLayers = 1;

    /// <summary>每次成熟给每株几层娇贵</summary>
    private const int DelicateLayers = 1;

    public BulbOrchidPlant() : base(name: "贝母兰", PlantType.BulbOrchid, growthTime: 3, coin: 4, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，自身与周围8格植物各获得{NutrientLayers}层滋养和{DelicateLayers}层娇贵。";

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

        //自身 + 周围 8 格（Get8Neighbors 只返回场上的植物，不会含自己）
        List<Plant> targets = Get8Neighbors();
        targets.Add(this);

        for (int i = 0; i < targets.Count; i++)
        {
            Plant p = targets[i];
            if (p == null || p.UI == null) continue;

            if (NutrientLayers != 0) p.buffs.Add(BuffType.Nutrient, null, NutrientLayers);
            if (DelicateLayers != 0) p.buffs.Add(BuffType.Delicate, null, DelicateLayers);
        }

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance?.eventAggregator.Publish(ref e);
    }
}
