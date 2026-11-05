using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 人工降雨：蓝色品质，价格35<br/>
/// <b>每天开始时，所有植物生长 1 次</b><br/>
/// <br/>
/// 与「花露」的区别：花露只影响花类，本遗物影响<b>全场所有植物</b>。<br/>
/// <br/>
/// 注意：<br/>
/// - 用 `WaterOnce(WaterSource.None)`（不算玩家浇水），所以不会触发「潮湿蘑菇」之类针对玩家浇水的效果。<br/>
/// - 必须**先快照成 List** 再遍历：生长会连锁成熟 / 死亡 / 生成新植物，直接遍历网格不安全。<br/>
/// - 每株之前都要判 `UI == null`（Destroy 会把 UI 置空）。<br/>
/// - 每株只浇 1 次（`WaterOnce` 单次），可能刚好让它成熟，也可能只是 +1 水。
/// </summary>
public class ArtificialRainRelic : Relic
{
    public ArtificialRainRelic() : base(RelicType.ArtificialRain, "人工降雨", 35, Rarity.Blue)
    {

    }

    public override string Description => "每天开始时，所有植物生长1次。";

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

        //先快照：生长过程中可能有植物成熟/死亡/生成新植物
        List<Plant> all = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                all.Add(p);
            }
        }

        foreach (Plant p in all)
        {
            //前面的生长可能已经引发了连锁（如昙花让别的植物成熟、火焰花烧毁植物）
            if (p == null || p.UI == null) continue;

            p.WaterOnce(WaterSource.None, this);
        }

        mp.UpdateUIs();
    }
}
