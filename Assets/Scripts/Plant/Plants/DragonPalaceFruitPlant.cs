using System.Collections.Generic;

/// <summary>
/// 龙宫果：果类，金色品质，价格40，成长值4，金币值4<br/>
/// 场上所有果类植物（含自己）成长值 -1，最低为 1；离开/死亡时还原。<br/>
/// 每天开始时，场上所有植物各生长 1 次。<br/>
/// <br/>
/// 成长值效果由 <see cref="BuffType.DragonPalaceGain"/> 表达（成长值越低越容易成熟，纯正效果）。
/// </summary>
public class DragonPalaceFruitPlant : AuraPlant
{
    /// <summary>
    /// 每天开始时每株植物生长的次数
    /// </summary>
    private const int DailyGrowTimes = 1;

    public DragonPalaceFruitPlant() : base(name: "龙宫果", PlantType.DragonPalaceFruit, growthTime: 4, coin: 4, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Fruit);
    }

    public override string Description => $"成熟时获得{coin}金币。种下后，场上所有果类植物成长值-1（最低为1）。每天开始时，场上所有植物各生长{DailyGrowTimes}次。";

    protected override BuffType AuraType => BuffType.DragonPalaceGain;

    /// <summary>影响全场所有果类（收集方式覆写成全场）</summary>
    protected override void CollectTargets(HashSet<Plant> output)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p != null) output.Add(p);
            }
        }
    }

    /// <summary>只影响果类</summary>
    protected override bool AcceptTarget(Plant p)
        => p != null && p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);

    /// <summary>「全场所有果类」包含自己</summary>
    protected override bool IncludeSelf => true;

    public override void Summon()
    {
        base.Summon();

        MainPlaying.Instance?.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance?.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);

        base.Destroy();
    }

    /// <summary>
    /// 每天开始：场上所有植物各生长 N 次（含自己，任何类型）
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：生长会连锁引发成熟/死亡/变形，直接遍历网格不安全
        List<Plant> targets = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                targets.Add(p);
            }
        }

        foreach (Plant p in targets)
        {
            for (int i = 0; i < DailyGrowTimes; i++)
            {
                //前面的生长可能已经把它（甚至自己）弄死了
                if (p == null || p.UI == null) break;

                //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
                p.WaterOnce(WaterSource.None, this);
            }
        }
    }
}
