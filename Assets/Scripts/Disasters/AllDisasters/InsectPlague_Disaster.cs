using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 虫灾：灾难期间，<b>每天随机一半植物</b>生长值 +1，第二天还原<br/>
/// <br/>
/// 加成走 <see cref="BuffType.InsectPlagueCurse"/>（来源 = 本灾难），
/// 每天开始时先把上一轮的诅咒全部摘掉，再重新挑一半挂上。
/// </summary>
public class InsectPlague_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.InsectPlague;

    public override string DisasterName => "虫灾";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：每天一半植物生长值+1，第二天重置。";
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
        //统一：先撤销上一轮被虫灾影响的植物的诅咒
        RemoveAllBuffsOfMine();

        //如果是等待最后一次恢复，恢复完直接结束灾难
        if (_isWaitingFinalRestore)
        {
            mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            End();
            return;
        }

        //收集场上所有存活植物（包含杂草）
        List<Plant> candidates = new List<Plant>();
        ForEachPlant(candidates.Add);

        //取一半，向下取整
        int pickCount = candidates.Count / 2;
        for (int i = 0; i < pickCount; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Plant target = candidates[idx];
            candidates.RemoveAt(idx);

            //Add 内部会刷 UI，并按新成长值检查「水够就成熟」
            target.buffs.Add(BuffType.InsectPlagueCurse, this, 1);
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
