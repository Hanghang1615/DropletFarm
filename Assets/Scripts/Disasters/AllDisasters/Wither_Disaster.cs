using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 萎靡：灾难期间，每天两个非白色植物金币产出归 0，第二天还原<br/>
/// <br/>
/// 加成走 <see cref="BuffType.WitherCurse"/>（来源 = 本灾难），
/// 每天开始时先把上一轮的诅咒全部摘掉，再重新挑两株挂上。
/// </summary>
public class Wither_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Wither;

    public override string DisasterName => "萎靡";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天两个非白色植物金币产出归0，第二天重置。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    private bool _isWaitingFinalRestore;

    public override void Activate()
    {
        base.Activate();
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        //统一：先撤销上一轮被萎靡的植物的诅咒
        RemoveAllBuffsOfMine();

        //如果是等待最后一次恢复，恢复完直接结束灾难
        if (_isWaitingFinalRestore)
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        //收集候选植物：存活、非白色品质（玉米/杂草/孢子不选）
        List<Plant> candidates = new List<Plant>();
        ForEachPlant(p =>
        {
            if (p.rarity != Rarity.White) candidates.Add(p);
        });

        int pickCount = Mathf.Min(2, candidates.Count);
        for (int i = 0; i < pickCount; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Plant target = candidates[idx];
            candidates.RemoveAt(idx);

            //Add 内部会刷 UI；WitherCurseBuff 会按当前完整金币值倒扣到 0
            target.buffs.Add(BuffType.WitherCurse, this, 1);
        }

        mp.UpdateUIs();

        RemainDays--;
        //倒计时归零，标记：下一轮开局只做恢复、不再选新植物，然后结束灾难
        if (RemainDays <= 0)
        {
            _isWaitingFinalRestore = true;
        }
    }
}
