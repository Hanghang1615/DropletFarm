using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 茁壮成长：绿色品质，价格15，唯一<br/>
/// <b>场上出现一株草类植物时，其上下左右 4 格中随机 2 株植物各生长 1 次</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「出现」= <see cref="PlantPlantedEventArgs"/>，覆盖：新买种下、灾难变形、神秘草变草、野草繁殖、孕生草繁殖等，
///   与「出生证明」「异果授粉」口径一致。<br/>
/// - 四周随机 2 株：不足 2 株时有多少长多少；不限标签，任何植物都可能被选中（同小喷菇口径）。<br/>
/// - 杂草带草标签，也算草类；「我全都要」给中心四格补的标签同样生效。<br/>
/// - 生长用 `WaterOnce(WaterSource.None)`（不算玩家浇水，不触发潮湿蘑菇等）。<br/>
/// - 必须先快照再遍历：生长会连锁成熟/死亡。
/// </summary>
public class ThrivingGrowthRelic : Relic
{
    /// <summary>每次触发随机挑几株四周植物</summary>
    private const int GrowCount = 2;

    public ThrivingGrowthRelic() : base(RelicType.ThrivingGrowth, "茁壮成长", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description =>
        $"场上出现1株草类植物时，四周随机{GrowCount}株植物生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant planted = e.plant;
        if (planted == null || planted.UI == null) return;

        //必须是草类
        if (planted.SpecialNames == null || !planted.SpecialNames.Contains(SpecialName.Grass)) return;

        //先快照：逐个生长会连锁成熟/死亡，边遍历边改不安全
        List<Plant> candidates = planted.Get4Neighbors();
        if (candidates == null || candidates.Count == 0) return;

        //随机挑不重复的 GrowCount 株（逐个随机取下标再移除），不足就有多少长多少
        int pick = Mathf.Min(GrowCount, candidates.Count);
        for (int i = 0; i < pick; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Plant target = candidates[index];
            candidates.RemoveAt(index);

            if (target == null || target.UI == null) continue;   //前面可能连锁弄死了

            //不算玩家浇水，统一走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            target.WaterOnce(WaterSource.None, this);
        }
    }
}
