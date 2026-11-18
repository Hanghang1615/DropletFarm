using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花海：蓝色品质，价格35，唯一<br/>
/// <b>每天开始时，若花类植物数量大于 10，则所有花类植物获取金币数 +3</b><br/>
/// <br/>
/// 细节：<br/>
/// - 界线是**严格大于 10**（即 ≥11 株才触发）。<br/>
/// - 走 <see cref="BuffType.FlowerSeaGain"/>（来源 = 本遗物），<b>非永久加成</b>：
///   持续型（同黄金草），每天开始按差值重算，层数固定不逐日叠加；
///   某天不达标就撤掉加成，卖掉遗物时 <see cref="BuffManager.RemoveAllFrom"/> 一次撤销。<br/>
/// - 「融合植物」带花标签，也算花类；持有「花之痴迷」时全场都算花类。
/// </summary>
public class FlowerSeaRelic : Relic
{
    /// <summary>触发所需的最少花类数量（严格大于这个值）</summary>
    private const int MinFlowerCountToTrigger = 10;

    /// <summary>触发时每株加多少金币（1 层 = +1 金币，一次挂满 CoinBonus 层）</summary>
    private const int CoinBonus = 4;

    public FlowerSeaRelic() : base(RelicType.FlowerSea, "花海", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"每天开始时，若花类植物多于{MinFlowerCountToTrigger}株，所有花类植物金币值+{CoinBonus}。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);

        //卖掉遗物：撤销本遗物挂在场上的全部加成（非永久）
        var mp = MainPlaying.Instance;
        if (mp != null && mp.plants != null)
        {
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p == null || p.UI == null) continue;

                    p.buffs.RemoveAllFrom(this);
                }
            }
        }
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

        //2) 按差值重算（非永久加成：达标挂满 CoinBonus 层，不达标/不再是花的撤掉）
        //   用快照里的花类集合判定「这株是不是花」，全场扫一遍保证离场的也清干净
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                int want = flowers.Contains(p) && flowers.Count > MinFlowerCountToTrigger
                    ? CoinBonus
                    : 0;
                int have = p.buffs.GetStack(BuffType.FlowerSeaGain, this);

                if (want == have) continue;

                p.buffs.Add(BuffType.FlowerSeaGain, this, want - have);
            }
        }
    }
}
