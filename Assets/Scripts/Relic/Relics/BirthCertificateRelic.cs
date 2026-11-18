using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 出生证明：金色品质，价格50，唯一<br/>
/// <b>场上出现一株草类植物时，其他植物各生长 1 次</b><br/>
/// <br/>
/// 与「孕生草」的区别：孕生草是植物本身、只影响草类；本遗物是全场生效、影响**全场所有**其它植物。<br/>
/// <br/>
/// 细节：<br/>
/// - 「出现」= <see cref="PlantPlantedEventArgs"/>（新买种下、灾难变形、野草繁殖等）。<br/>
/// - **不含刚出现的草自己**（用户指定）。<br/>
/// - 生长用 `WaterOnce(WaterSource.None)`（不算玩家浇水，不触发潮湿蘑菇等）。<br/>
/// - **连锁限深**：野草成熟会在邻格种下新野草 → 再次触发本回调，用 <see cref="MaxDepth"/> 掐断。<br/>
/// - 必须先快照成 List 再遍历：生长会连锁成熟/死亡/生成新植物。
/// </summary>
public class BirthCertificateRelic : Relic
{
    /// <summary>每次触发的生长次数</summary>
    private const int GrowTimes = 1;

    /// <summary>
    /// 连锁深度上限：野草成熟会在邻格种新野草 → 又触发本回调，所以必须限深<br/>
    /// 场地只有 16 格，正常连锁远达不到这个值
    /// </summary>
    private const int MaxDepth = 8;

    /// <summary>当前连锁深度</summary>
    private int depth;

    public BirthCertificateRelic() : base(RelicType.BirthCertificate, "出生证明", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description =>
        $"场上出现1株草类植物时，其他植物各生长{GrowTimes}次。";

    public override void Activate()
    {
        depth = 0;
        MainPlaying.Instance.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        depth = 0;
    }

    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant planted = e.plant;
        if (planted == null || planted.UI == null) return;

        //必须是草类
        if (planted.SpecialNames == null || !planted.SpecialNames.Contains(SpecialName.Grass)) return;

        if (depth >= MaxDepth) return;

        depth++;
        try
        {
            //先快照全场植物（生长会连锁成熟/死亡/生成新植物，不能边遍历网格边改）
            List<Plant> targets = new();
            var mp = MainPlaying.Instance;
            if (mp == null || mp.plants == null) return;

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p == null || p.UI == null) continue;
                    if (p == planted) continue;   //不含刚出现的草自己

                    targets.Add(p);
                }
            }

            foreach (Plant p in targets)
            {
                if (p == null || p.UI == null) continue;   //前面可能连锁弄死了

                for (int i = 0; i < GrowTimes; i++)
                {
                    if (p.UI == null) break;
                    p.WaterOnce(WaterSource.None, this);
                }
            }
        }
        finally
        {
            depth--;
        }
    }
}
