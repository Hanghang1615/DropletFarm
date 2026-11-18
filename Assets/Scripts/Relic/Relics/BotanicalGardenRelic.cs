using UnityEngine;

/// <summary>
/// 植物园：绿色品质，价格15<br/>
/// 每天开始时，场上每有一个植物就获得1金币
/// </summary>
public class BotanicalGardenRelic : Relic
{
    public BotanicalGardenRelic() : base(RelicType.BotanicalGarden, "植物园", 15, Rarity.Green)
    {

    }

    public override string Description => "每天开始时，场上每有1株植物就获得2金币。";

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
        int plantCount = mp.GetPlantCount();
        if (plantCount <= 0) return;

        mp.coin += plantCount*2;
        SummonCoinNumber(plantCount*2);   //格子左侧飘金币
        mp.UpdateUIs();
    }
}
