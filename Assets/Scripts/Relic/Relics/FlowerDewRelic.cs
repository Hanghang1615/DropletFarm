using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花露：绿色品质，价格15<br/>
/// 每天开始时，所有花类植物生长1次
/// </summary>
public class FlowerDewRelic : Relic
{
    public FlowerDewRelic() : base(RelicType.FlowerDew, "花露", 15, Rarity.Green)
    {

    }

    public override string Description => "每天开始时，所有花类植物生长1次。";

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

        //先快照成列表，生长过程中可能有植物成熟/死亡，直接遍历网格不安全
        List<Plant> flowers = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.SpecialNames == null) continue;
                if (p.SpecialNames.Contains(SpecialName.Flower)) flowers.Add(p);
            }
        }

        foreach (Plant p in flowers)
        {
            //前面的生长可能已经引发了连锁（如昙花让别的植物成熟、火焰花烧毁植物）
            //所以每株都要确认还活着（Destroy 会把 UI 置空）
            if (p == null || p.UI == null) continue;

            p.WaterOnce(WaterSource.None, this);
        }

        mp.UpdateUIs();
    }
}
