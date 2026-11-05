using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 信息素：蓝色品质，价格30，唯一<br/>
/// <b>每天开始时，场上每有 1 种不同的果类植物，就随机让 1 株果类植物成熟 1 次</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「不同品种」按 `HashSet<PlantType>` 统计（同种多株只算 1 种）。<br/>
/// - 触发次数 = 品种数（按 <see cref="TypesPerTrigger"/> 均分），每次**独立随机**挑一株果类（可能重复选中同一株）。<br/>
/// - 「成熟 1 次」= 直接调 <see cref="Plant.Maturing"/>（会真发钱、发成熟事件、可能连锁）。<br/>
/// - 每轮都重新筛存活果类：上一轮可能把它弄死了；也遵守 `MatureLimitPerDay`。<br/>
/// - 「花之痴迷」会让全场算花类但不影响果类，所以不会干扰本遗物。
/// </summary>
public class PheromoneRelic : Relic
{
    /// <summary>每多少种果类触发一次</summary>
    private const int TypesPerTrigger = 1;

    public PheromoneRelic() : base(RelicType.Pheromone, "信息素", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每天开始时，场上每有{TypesPerTrigger}种不同的果类植物，就随机1株果类植物成熟1次。";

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

        //1) 统计果类：品种数 + 存活果类列表
        HashSet<PlantType> types = new();
        List<Plant> fruits = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.SpecialNames == null) continue;
                if (!p.SpecialNames.Contains(SpecialName.Fruit)) continue;

                types.Add(p.type);
                fruits.Add(p);
            }
        }

        int times = Mathf.FloorToInt(types.Count / (float)TypesPerTrigger);
        if (times <= 0) return;

        //2) 每次独立随机挑一株成熟
        for (int i = 0; i < times; i++)
        {
            //每轮重新筛存活果类：上一轮的成熟可能连锁弄死了它/别的植物
            List<Plant> alive = fruits.FindAll(p => p != null && p.UI != null);
            if (alive.Count == 0) break;

            Plant target = alive[Random.Range(0, alive.Count)];

            //遵守每日成熟上限
            if (!target.HasMatureQuota) continue;

            //报告：记成「信息素直接催熟了这株」
            GameStats.TrackForcedMaturity(this, target, target.Maturing);
        }

        mp.UpdateUIs();
    }
}
