using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花海：蓝色品质，价格35，唯一<br/>
/// <b>每天开始时，若花类植物数量大于 10，则所有花类植物获取金币数 +1</b><br/>
/// <br/>
/// 细节：<br/>
/// - 界线是**严格大于 10**（即 ≥11 株才触发）。<br/>
/// - 走 <see cref="BuffType.FlowerSeaGain"/>（来源 = 本遗物），每天可叠加一层。<br/>
/// - 「融合植物」带花标签，也算花类；持有「花之痴迷」时全场都算花类。
/// </summary>
public class FlowerSeaRelic : Relic
{
    /// <summary>触发所需的最少花类数量（严格大于这个值）</summary>
    private const int MinFlowerCountToTrigger = 10;

    /// <summary>触发时每株加多少金币</summary>
    private const int CoinBonus = 1;

    public FlowerSeaRelic() : base(RelicType.FlowerSea, "花海", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每天开始时，若花类植物多于{MinFlowerCountToTrigger}株，所有花类植物获取金币数+{CoinBonus}。";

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

        //1) 快照全场花类（生长/发钱可能连锁改变场地）
        List<Plant> flowers = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null || p.SpecialNames == null) continue;

                if (p.SpecialNames.Contains(SpecialName.Flower)) flowers.Add(p);
            }
        }

        //2) 数量不够就不触发
        if (flowers.Count <= MinFlowerCountToTrigger) return;

        //3) 所有花类都吃加成（走 Buff，来源 = 本遗物，卖掉时自动撤销）
        foreach (Plant p in flowers)
        {
            if (p == null || p.UI == null) continue;

            p.buffs.Add(BuffType.FlowerSeaGain, this, CoinBonus);
        }
    }
}
