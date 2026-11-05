using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 熟果香：绿色品质，价格15<br/>
/// 果类植物成熟时，25% 概率让另外一个随机果类植物生长1次<br/>
/// <br/>
/// 「另外一个」= 排除掉刚成熟的那一株；场上只有那一株时不触发
/// </summary>
public class RipeFruitAromaRelic : Relic
{
    /// <summary>
    /// 触发概率
    /// </summary>
    private const float TriggerChance = 0.25f;

    /// <summary>
    /// 当前递归深度：防止概率改动/多个同类遗物时链路过深导致栈溢出
    /// </summary>
    private int depth;

    /// <summary>
    /// 递归深度上限（每层都要 25% 运气 + 目标真的成熟才会继续，正常远达不到）
    /// </summary>
    private const int MaxDepth = 32;

    public RipeFruitAromaRelic() : base(RelicType.RipeFruitAroma, "熟果香", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"果类植物成熟时，{TriggerChance * 100f:F0}%概率让另外一个随机果类植物生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnFruitMaturing);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnFruitMaturing);
    }

    /// <summary>
    /// 果类植物成熟：按概率让另外一个随机果类生长
    /// </summary>
    private void OnFruitMaturing(PlantMaturingEventArgs e)
    {
        //成熟连锁里植物可能已经死了（Destroy 会把 UI 置空）
        Plant matured = e.plant;
        if (matured == null || matured.UI == null) return;
        if (!IsFruit(matured)) return;

        if (depth >= MaxDepth) return;
        if (Random.value >= TriggerChance) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //候选：场上所有果类，排除刚成熟的那一株
        List<Plant> pool = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p == matured) continue;
                if (!IsFruit(p)) continue;

                pool.Add(p);
            }
        }

        //场上没有「另外一个果类」→ 不触发
        if (pool.Count == 0) return;

        Plant target = pool[Random.Range(0, pool.Count)];

        depth++;
        try
        {
            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            target.WaterOnce(WaterSource.None, this);
        }
        finally
        {
            depth--;
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
