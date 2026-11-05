using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 果篮：蓝色品质，价格50，唯一<br/>
/// 每天开始时，场上每有 <b>2 种</b>不同的果类植物，所有果类植物生长一次（向下取整）<br/>
/// 例：场上有 3 种果类 → 每株果类各生长 1 次；4 种 → 各生长 2 次
/// </summary>
public class FruitBasketRelic : Relic
{
    /// <summary>每多少种果类让全场果类生长一次</summary>
    private const int TypesPerGrow = 2;

    public FruitBasketRelic() : base(RelicType.FruitBasket, "果篮", 50, Rarity.Golden,isUnique: true)
    {

    }

    public override string Description => $"每天开始时，场上每有{TypesPerGrow}种不同的果类植物，所有果类植物生长1次（向下取整）。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //同时统计「品种数」和「所有果类」（先快照，生长会连锁死亡/变形）
        HashSet<PlantType> types = new();
        List<Plant> fruits = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (!IsFruit(p)) continue;

                types.Add(p.type);
                fruits.Add(p);
            }
        }

        int growTimes = types.Count / TypesPerGrow;   //每 TypesPerGrow 种果类长一次
        if (growTimes <= 0) return;

        foreach (Plant p in fruits)
        {
            for (int i = 0; i < growTimes; i++)
            {
                //前面的生长可能已经把它弄死了
                if (p == null || p.UI == null) break;

                //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
                p.WaterOnce(WaterSource.None, this);
            }
        }

        //遗物格子上飘一个「每种长了几次」，让玩家看得出触发强度
        //注意：果篮只是让别人生长，并没有真的给玩家加水，所以用「不计入累计」的版本
        SummonWaterNumberVisual(growTimes);

        mp.UpdateUIs();
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
