using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 阵雨：金色品质，价格50，非唯一<br/>
/// <b>每天开始时，随机选取「一整排」或「一整列」（<u>二选一，不会同时</u>），
/// 该排/该列上的所有植物各生长 3 次</b><br/>
/// <br/>
/// 细节：<br/>
/// - 先掷一次决定是**排**还是**列**，再掷一次决定是**第几排/第几列**。<br/>
/// - 与「十字菇」不同：十字菇是「行+列交叉、不含自己、各长 1 次」；
///   本遗物是**只动一条线**（整排或整列，没有中心，线上的植物全部包含）。<br/>
/// - 用 `WaterOnce(WaterSource.None)`（不算玩家浇水）。<br/>
/// - 必须先快照成 List 再遍历：生长会连锁成熟/死亡/生成新植物。<br/>
/// - 每株每轮都判 `UI == null`（可能被上一轮连锁弄死）。
/// </summary>
public class ShowerRelic : Relic
{
    /// <summary>每株生长次数</summary>
    private const int GrowTimes = 3;

    public ShowerRelic() : base(RelicType.Shower, "阵雨", 50, Rarity.Golden)
    {

    }

    public override string Description =>
        $"每天开始时，随机1排或1列（只取其一）的植物各生长{GrowTimes}次。";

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

        //① 只掷一次：这次抽的是「一排」还是「一列」（二选一，绝不两条线一起）
        bool isRow = Random.value < 0.5f;

        //② 再掷一次：抽第几排 / 第几列
        int index = Random.Range(0, mp.size);

        //先快照成 List（生长会连锁成熟/死亡/生成新植物，直接遍历网格不安全）
        List<Plant> targets = new();

        if (isRow)
        {
            //第 index 排：plants[index][x]
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[index][x];
                if (p == null || p.UI == null) continue;

                targets.Add(p);
            }
        }
        else
        {
            //第 index 列：plants[y][index]
            for (int y = 0; y < mp.size; y++)
            {
                Plant p = mp.plants[y][index];
                if (p == null || p.UI == null) continue;

                targets.Add(p);
            }
        }

        if (targets.Count == 0) return;

        foreach (Plant p in targets)
        {
            if (p == null || p.UI == null) continue;

            for (int i = 0; i < GrowTimes; i++)
            {
                if (p.UI == null) break;
                p.WaterOnce(WaterSource.None, this);
            }
        }

        mp.UpdateUIs();
    }
}
