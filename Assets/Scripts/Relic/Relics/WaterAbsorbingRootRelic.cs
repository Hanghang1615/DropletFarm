using UnityEngine;

/// <summary>
/// 吸水草根：蓝色品质，价格30，唯一<br/>
/// 每天开始时，场上每有4个草类植物就获得1滴水
/// </summary>
public class WaterAbsorbingRootRelic : Relic
{
    /// <summary>
    /// 每多少株草类植物换1滴水
    /// </summary>
    private const int GrassPerWater = 4;

    public WaterAbsorbingRootRelic() : base(RelicType.WaterAbsorbingRoot, "吸水草根", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description => $"每天开始时，场上每有{GrassPerWater}株草类植物就获得1滴水。";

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
        int grassCount = CountGrass(mp);
        int gain = grassCount / GrassPerWater;   //每满4株换1滴水，不足4株不给
        if (gain <= 0) return;

        mp.waterCount += gain;
        SummonWaterNumber(gain);   //格子左侧飘水
        mp.UpdateUIs();
    }

    /// <summary>
    /// 统计场上草类植物数量
    /// </summary>
    private static int CountGrass(MainPlaying mp)
    {
        int count = 0;
        if (mp == null || mp.plants == null) return count;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.SpecialNames == null) continue;
                if (p.SpecialNames.Contains(SpecialName.Grass)) count++;
            }
        }

        return count;
    }
}
