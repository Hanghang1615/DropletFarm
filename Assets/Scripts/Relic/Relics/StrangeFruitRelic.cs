using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 奇异果：蓝色品质，价格35，唯一，果流派<br/>
/// <b>每天随机一行或一列，该线上的果类植物获取金币数 +50%（乘区），第二天重新 roll</b><br/>
/// <br/>
/// 细节：<br/>
/// - 每天开始时（<see cref="BeforeOneDayStartEventArgs"/>，最前面）：先撤销昨天那条线的全部加成，
///   再 roll 新线、给线上的果类挂 <see cref="BuffType.StrangeFruitGain"/>（来源 = 本遗物）。<br/>
/// - <b>当天新种到该线的果类不补</b>（用户 2026-11-17 确认）：加成只属于 roll 那一刻在场的果。<br/>
/// - +50% 走 <see cref="DataLayer.Mul"/> 乘区（先加后乘再加），与金币类加法增益互不干扰、可叠乘。<br/>
/// - 卖遗物：全场 RemoveAllFrom 一次撤销；果死亡时 Buff 随植物 Clear 自然消失。<br/>
/// - 被「花之痴迷」等补上果标签的植物在 roll 当时算果，照挂。
/// </summary>
public class StrangeFruitRelic : Relic
{
    /// <summary>金币乘区加成（百分比）</summary>
    private const int CoinMulPercent = 50;

    public StrangeFruitRelic() : base(RelicType.StrangeFruit, "奇异果", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每天随机一行或一列，该线上的果类植物金币值+{CoinMulPercent}%，第二天重新随机。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        //买下当天立刻 roll 一次（事件已经发完了，不等明天）
        Reroll();
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        RemoveBuffFromAll();
    }

    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        Reroll();
    }

    /// <summary>撤销旧线加成 → roll 新线 → 给线上果类挂 +50%</summary>
    private void Reroll()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //1) 撤掉昨天那条线的全部加成
        RemoveBuffFromAll();

        //2) roll：行或列 + 下标
        bool isRow = Random.value < 0.5f;
        int line = Random.Range(0, mp.size);

        //3) 该线上的果类挂 buff（先快照：Add 会改金币，理论上可能连锁）
        List<Plant> targets = new();
        for (int i = 0; i < mp.size; i++)
        {
            Plant p = isRow ? mp.plants[line][i] : mp.plants[i][line];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Fruit)) continue;

            targets.Add(p);
        }

        foreach (Plant p in targets)
        {
            if (p == null || p.UI == null) continue;

            p.buffs.Add(BuffType.StrangeFruitGain, this, 1);
        }
    }

    /// <summary>全场撤销本遗物的金币乘区加成</summary>
    private void RemoveBuffFromAll()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        List<Plant> snapshot = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                snapshot.Add(p);
            }
        }

        foreach (Plant p in snapshot)
        {
            if (p == null || p.UI == null) continue;

            p.buffs.RemoveAllFrom(this);
        }
    }
}
