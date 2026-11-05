using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 变异：灾难期间每天把一个随机非白色植物变为随机绿色植物<br/>
/// <br/>
/// 细节：<br/>
/// - 目标只从**非白色**存活植物里抽（白色：玉米 / 杂草 / 孢子 / 菟丝子 / 吞金蔓 / 塑料植物）。<br/>
/// - 变成的植物只从**绿色品质**里抽，并**排除目标当前的类型**，保证玩家看得出变化。<br/>
/// - 变形走 <see cref="MainPlaying.ChangePlant"/>：复用格子与预制体，会发布「种下」事件，
///   所以孕生草、黄金果光环、遗物等都能正常响应。<br/>
/// - 天数用 <see cref="DisasterBase.TickDay"/> 在**当天效果执行之前**扣：<br/>
///   扣完发现已经过完最后一天就只做收尾，所以玩家能完整看到并感受 3 天（对应 <see cref="DurationDays"/>）。<br/>
///   天数不能放到「一天结束」的 BeforeOneDayEnd 去减：那里比「新一天」的 AfterOneDayStart 更早，会少生效一天。
/// </summary>
public class Mutation_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Mutation;

    public override string DisasterName => "变异";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天把一株随机非白色植物变为随机绿色植物。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    /// <summary>
    /// 全部绿色品质的植物类型（懒加载缓存，避免每天重复 new 48 个实例）
    /// </summary>
    private static List<PlantType> greenTypes;

    public override void Activate()
    {
        base.Activate();

        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    public override void End()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);

        base.End();
    }

    /// <summary>新的一天：先扣天数，过完最后一天就收尾，否则随机变异一株</summary>
    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //过完最后一天：今天只做收尾，不再变异一次
        if (TickDay())
        {
            End();
            return;
        }

        MutateOnce();
    }

    /// <summary>
    /// 随机挑一株非白色植物，变成另一个绿色品质的植物
    /// </summary>
    private void MutateOnce()
    {
        var mpp = MainPlaying.Instance;
        if (mpp == null || mpp.plants == null) return;

        //1) 收集非白色的存活植物（先快照：变形会连锁触发成熟/死亡/光环重算）
        List<Plant> candidates = new();
        for (int y = 0; y < mpp.size; y++)
        {
            for (int x = 0; x < mpp.size; x++)
            {
                Plant p = mpp.plants[y][x];
                if (p == null || p.UI == null) continue;
                if (p.rarity == Rarity.White) continue;

                candidates.Add(p);
            }
        }

        if (candidates.Count == 0) return;

        Plant target = candidates[Random.Range(0, candidates.Count)];

        //2) 从绿色品质里抽一个「和它当前类型不同」的
        List<PlantType> pool = GetGreenTypes();
        List<PlantType> valid = new();
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != target.type) valid.Add(pool[i]);
        }

        if (valid.Count == 0) return;

        PlantType pick = valid[Random.Range(0, valid.Count)];
        Plant newPlant = PlantFactory.Instance.GetPlant(pick);

        //3) 原地替换（目标是非白色，不会触发塑料植物的免死）
        mpp.ChangePlant(target, newPlant);
    }

    /// <summary>
    /// 取全部绿色品质植物类型（只算一次）
    /// </summary>
    private static List<PlantType> GetGreenTypes()
    {
        if (greenTypes != null) return greenTypes;

        greenTypes = new List<PlantType>();
        foreach (PlantType t in System.Enum.GetValues(typeof(PlantType)))
        {
            Plant temp = PlantFactory.Instance.GetPlant(t);
            if (temp != null && temp.rarity == Rarity.Green) greenTypes.Add(t);
        }

        return greenTypes;
    }
}
