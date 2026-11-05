using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LotusPlant : Plant
{
    /// <summary>水滴为 0 时额外获得的水</summary>
    private const int WaterGain = 2;

    /// <summary>水滴为 0 时额外获得的金币（进 tempCoinBonus，本次成熟生效）</summary>
    private const int CoinGain = 5;

    public LotusPlant() : base(name: "莲花", PlantType.Lotus, growthTime: 4, coin: 4, price: 6)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin.Value()}金币；若成熟时玩家水滴为0，额外获得{WaterGain}滴水和{CoinGain}金币。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay) return;

        //必须在 base.Maturing() 之前加成：base 里读的是 coin（已含 tempCoinBonus）
        if (MainPlaying.Instance.waterCount == 0)
        {
            MainPlaying.Instance.waterCount += WaterGain;
            MainPlaying.Instance.UpdateUIs();
            tempCoinBonus += CoinGain;
        }

        base.Maturing();
    }
}