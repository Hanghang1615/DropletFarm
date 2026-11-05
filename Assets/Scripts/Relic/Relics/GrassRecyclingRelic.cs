using UnityEngine;

/// <summary>
/// 小草回收站：绿色品质，价格15<br/>
/// 草类植物死亡时，获得其价格33%的金币
/// </summary>
public class GrassRecyclingRelic : Relic
{
    /// <summary>
    /// 按植物价格的多少比例返还金币
    /// </summary>
    private const float RefundRate = 0.33f;

    public GrassRecyclingRelic() : base(RelicType.GrassRecycling, "小草回收站", 15, Rarity.Green, isUnique: true)
    {
    }

    public override string Description => $"草类植物死亡时，获得其价格{RefundRate * 100f:F0}%的金币。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDied);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDied);
    }

    /// <summary>
    /// 草类植物死亡（铲除、被除草剂、被其他植物顶掉、灾难致死都会触发）
    /// </summary>
    private void OnPlantDied(PlantDeathEventArgs e)
    {
        Plant dead = e.plant;
        if (dead == null) return;
        if (dead.SpecialNames == null || !dead.SpecialNames.Contains(SpecialName.Grass)) return;

        int gain = Mathf.FloorToInt(dead.price * GameSettings.PriceMultiplierFor(dead.rarity) * RefundRate);
        if (gain <= 0) return;

        var mp = MainPlaying.Instance;
        mp.coin += gain;

        //格子左侧飘金币
        SummonCoinNumber(gain);

        //此刻 plants 里还残留着 UI 已置空的植株，只能单独刷新金币文本
        mp.RefreshCoinUI();
    }
}
