using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 兔耳兰：兰类，绿色品质，售价10，成长值4，金币值4<br/>
/// <b>成熟时，上下左右 4 格植物各获得 1 层娇贵；四周植物的娇贵层数<b>合计</b>每有 4 层，自身获得 1 层滋养</b><br/>
/// <br/>
/// 细节：<br/>
/// - 先发娇贵，再统计合计（所以本次刚发出去的那几层也算数）。<br/>
/// - 合计 ÷4 向下取整：3 个邻居合计 6 层 → 自己 +1 层滋养。<br/>
/// - 只统计<b>上下左右 4 格</b>（不含斜角），空地跳过。
/// </summary>
public class RabbitEarOrchidPlant : Plant
{
    /// <summary>每次成熟让每个邻居获得几层娇贵</summary>
    private const int DelicateLayersPerNeighbor = 1;

    /// <summary>邻居娇贵合计每多少层换自身 1 层滋养</summary>
    private const int DelicatePerNutrient = 4;

    public RabbitEarOrchidPlant() : base(name: "兔耳兰", PlantType.RabbitEarOrchid, growthTime: 4, coin: 4, price: 10)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，上下左右4格植物各获得{DelicateLayersPerNeighbor}层娇贵；" +
        $"四周植物的娇贵层数合计每有{DelicatePerNutrient}层，自身获得1层滋养。";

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

        //1) 四周植物各 +1 层娇贵
        List<Plant> neighbors = Get4Neighbors();

        for (int i = 0; i < neighbors.Count; i++)
        {
            Plant p = neighbors[i];
            if (p == null || p.UI == null) continue;

            p.buffs.Add(BuffType.Delicate, null, DelicateLayersPerNeighbor);
        }

        //2) 统计四周娇贵合计（含刚发出去的那几层）
        int total = 0;

        for (int i = 0; i < neighbors.Count; i++)
        {
            Plant p = neighbors[i];
            if (p == null || p.UI == null) continue;

            total += p.buffs.GetStack(BuffType.Delicate);
        }

        int layers = total / DelicatePerNutrient;
        if (layers > 0) buffs.Add(BuffType.Nutrient, null, layers);

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance?.eventAggregator.Publish(ref e);
    }
}
