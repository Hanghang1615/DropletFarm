using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WildGrassPlant : Plant
{
    public WildGrassPlant() : base(name: "野草", PlantType.WildGrass, growthTime: 2, coin: 2, price: 4, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{coin}金币，周围8格随机空地生成一株野草，其获取金币值有60%概率比母体多1";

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

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        List<(int x, int y)> emptyPos = new List<(int x, int y)>();
        int[] dx = { -1, 0, 1, -1, 1, -1, 0, 1 };
        int[] dy = { -1, -1, -1, 0, 0, 1, 1, 1 };
        for (int i = 0; i < 8; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            if (nx >= 0 && nx < MainPlaying.Instance.size && ny >= 0 && ny < MainPlaying.Instance.size)
            {
                if (MainPlaying.Instance.plants[ny][nx] == null)
                {
                    emptyPos.Add((nx, ny));
                }
            }
        }

        if (emptyPos.Count > 0)
        {
            var pick = emptyPos[Random.Range(0, emptyPos.Count)];
            Plant newWildGrass = PlantFactory.Instance.GetPlant(PlantType.WildGrass);

            // 25%概率，子代coin = 母体coin + 1
            if (Random.value < 0.6f)
            {
                newWildGrass.coin.baseValue = coin.Value() + 1;
            }
            else
            {
                newWildGrass.coin.baseValue = coin.Value();
            }
            MainPlaying.Instance.PlantAt(newWildGrass, pick.x, pick.y);
        }
    }
}
