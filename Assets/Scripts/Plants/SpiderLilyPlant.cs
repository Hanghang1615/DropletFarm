using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 彼岸花：花类，蓝色品质，售价12，成长值4，金币值3<br/>
/// 成熟后死亡；成熟时本行与本列的所有其他花类植物金币值+2，并各成熟 1 次
/// </summary>
public class SpiderLilyPlant : Plant
{
    /// <summary>给本行本列其他花类加的金币值</summary>
    private const int CoinBonus = 2;

    /// <summary>给本行本列其他花类触发的成熟次数</summary>
    private const int MatureTimes = 1;

    public SpiderLilyPlant() : base(name: "彼岸花", PlantType.SpiderLily, growthTime: 4, coin: 3, price: 12, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description =>
        $"成熟时获得{Coin}金币，然后自身死亡；本行本列的其他花类植物金币值+{CoinBonus}并成熟{MatureTimes}次。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        var mp = MainPlaying.Instance;

        //先发钱（此时未加成自己，与描述一致：不含自己）
        GainCoin(Coin);
        UI.SummonCoinNumber(Coin);
        water = 0;
        tempCoinBonus = 0;
        UI?.UpdateInfos();

        //收集「本行 + 本列」的其他花类植物
        //必须在移除自己之前采集：之后网格里就没自己了，也无法用坐标推导
        List<Plant> targets = new();

        for (int nx = 0; nx < mp.size; nx++)
        {
            if (nx == x) continue;   //排除自己
            Plant p = mp.plants[y][nx];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Flower)) continue;
            targets.Add(p);
        }

        for (int ny = 0; ny < mp.size; ny++)
        {
            if (ny == y) continue;   //排除自己
            Plant p = mp.plants[ny][x];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Flower)) continue;
            targets.Add(p);
        }

        //先发成熟事件（此时自己还在场上，与其它植物一致）
        PlantMaturingEventArgs e = new() { plant = this };
        mp.eventAggregator.Publish(ref e);

        //⚠ 先移除自己再做后续处理：
        //本行/本列可能还有另一株彼岸花，它被我们催熟时会把「仍在场上的我们」当成目标，
        //形成 Maturing 重入（重复发钱、重复移除）。先退场就能从根源上断开。
        mp.RemovePlant(this);

        foreach (Plant p in targets)
        {
            //前面的成熟可能已经把它弄死了（例如它也是彼岸花）
            if (p == null || p.UI == null) continue;

            //金币值 +2（永久，写基础 coin）
            p.coin += CoinBonus;
            p.UI.UpdateInfos();
        }

        //统一成熟（加成先全部落地，再一起成熟，避免先成熟的彼岸花把后面的目标提前弄没）
        foreach (Plant p in targets)
        {
            if (p == null || p.UI == null) continue;

            for (int i = 0; i < MatureTimes; i++)
            {
                if (p == null || p.UI == null) break;

                //一天最多成熟到今日本植物的上限，已经到上限就不再触发（与 WaterOnce 的判定保持一致）
                if (p.MatureCount >= p.MatureLimitPerDay) break;

                //报告：记成「彼岸花直接催熟了这株」
                GameStats.TrackForcedMaturity(this, p, p.Maturing);
            }
        }
    }
}
