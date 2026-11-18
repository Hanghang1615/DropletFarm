using System.Collections.Generic;
using UnityEngine;

public class Plague_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.Plague;

    public override string DisasterName => "瘟疫";
    public override string Description => "立即随机死亡2株植物";
    public override bool IsInstant => true;

    public override int RemainDays { get; set; } = 0;

    public override void Activate()
    {
        base.Activate();
        // 订阅【一天开始后】执行瘟疫效果
        mp.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        // 订阅【一天结束后】用来收尾、退订、清除灾难提示
        mp.eventAggregator.Subscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        List<Plant> validPlants = new List<Plant>();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];

                //白色植物也可以被选中（用户指定）；塑料植物的免死在 RemovePlant 里照常生效
                if (p != null && p.UI != null)
                {
                    validPlants.Add(p);
                }
            }
        }

        int killCount = Mathf.Min(2, validPlants.Count);
        for (int i = 0; i < killCount; i++)
        {
            int randomIndex = Random.Range(0, validPlants.Count);
            Plant target = validPlants[randomIndex];
            validPlants.RemoveAt(randomIndex);
            mp.RemovePlant(target);
        }
        mp.UpdateUIs();
    }

    private void OnAfterDayEnd(AfterOneDayEndEventArgs args)
    {
        // 当天结束时再退订、关闭灾难，保证灾难提示能显示一整天
        mp.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        mp.eventAggregator.Unsubscribe<AfterOneDayEndEventArgs>(OnAfterDayEnd);
        End();
    }

    public override void End()
    {
        base.End();
    }
}
