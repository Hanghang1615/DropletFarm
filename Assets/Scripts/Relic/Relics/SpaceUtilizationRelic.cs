using UnityEngine;

/// <summary>
/// 空间利用：绿色品质，价格10<br/>
/// 每天开始时，场上每有一个空地就获得1金币
/// </summary>
public class SpaceUtilizationRelic : Relic
{
    public SpaceUtilizationRelic() : base(RelicType.SpaceUtilization, "空间利用", 10, Rarity.Green)
    {

    }

    public override string Description => "每天开始时，场上每有1个空地就获得2金币。";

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
        int emptyCount = mp.GetEmptyCellCount();
        if (emptyCount <= 0) return;

        mp.coin += emptyCount * 2;
        SummonCoinNumber(emptyCount * 2);   //格子左侧飘金币
        mp.UpdateUIs();
    }
}
