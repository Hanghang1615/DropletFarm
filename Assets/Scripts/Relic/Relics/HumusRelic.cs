using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 腐殖土：绿色品质，价格15，唯一<br/>
/// 草类植物死亡时，其上下左右4格中随机2株植物各生长1次<br/>
/// <br/>
/// ⚠️ 和「死亡草」组合起来极易出问题，这里做了三重保护：<br/>
/// 1. **队列化处理**（不是递归）：死亡事件只入队，最外层一次性迭代处理，避免连锁把栈打穿；<br/>
/// 2. **批次上限**：一次死亡引发的联动最多处理 MaxDeathsPerBatch 个死亡，超出直接丢弃剩余队列；<br/>
/// 3. **目标快照 + 存活校验**：每次生长前重新确认目标还活着（生长会连锁弄死别的植物）。<br/>
/// <br/>
/// 死亡位置取自 `dead.x / dead.y`：`RemovePlant` 是「先 Destroy（置空 UI + 发死亡事件）、
/// 后清网格」，所以死亡事件发生时植物**还在** plants 网格里，坐标可用，但它自己会被 UI==null 过滤掉。
/// </summary>
public class HumusRelic : Relic
{
    /// <summary>
    /// 每次死亡随机挑几株四周植物（不足就有多少长多少；不限标签，同茁壮成长口径）
    /// </summary>
    private const int GrowCount = 2;

    /// <summary>
    /// 一次批次最多处理多少个草类死亡（含连锁产生的）
    /// </summary>
    private const int MaxDeathsPerBatch = 100;

    /// <summary>
    /// 等待处理的已死草类
    /// </summary>
    private readonly Queue<Plant> pending = new();

    /// <summary>
    /// 是否正在处理批次（连锁产生的死亡只入队，不递归）
    /// </summary>
    private bool processing;

    public HumusRelic() : base(RelicType.Humus, "腐殖土", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"草类植物死亡时，其四周随机{GrowCount}株植物各生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);

        pending.Clear();
        processing = false;
    }

    /// <summary>
    /// 有草类死亡：入队；如果当前不在处理中，顺便把队列跑完
    /// </summary>
    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        Plant dead = e.plant;
        if (dead == null) return;
        if (!IsGrass(dead)) return;

        pending.Enqueue(dead);

        //已经在一轮处理里了：交给外层循环，不递归
        if (processing) return;

        processing = true;
        try
        {
            int handled = 0;

            while (pending.Count > 0)
            {
                //防御性上限：极端组合（死亡草 + 大量草）下，超出就直接丢弃剩余队列
                if (++handled > MaxDeathsPerBatch) break;

                HandleOneDeath(pending.Dequeue());
            }
        }
        finally
        {
            //无论正常结束还是被上限打断，都要把状态清干净
            pending.Clear();
            processing = false;
        }
    }

    /// <summary>
    /// 处理一次草类死亡：上下左右4格中随机挑 GrowCount 株植物各生长1次
    /// </summary>
    private void HandleOneDeath(Plant dead)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：后面的生长会连锁引发成熟/死亡/变形，直接遍历网格不安全
        List<Plant> candidates = new();

        int[][] dir4 = new int[][]
        {
            new int[] { 0, -1 },
            new int[] { 0, 1 },
            new int[] { -1, 0 },
            new int[] { 1, 0 },
        };

        foreach (var dir in dir4)
        {
            int nx = dead.x + dir[0];
            int ny = dead.y + dir[1];
            if (nx < 0 || nx >= mp.size || ny < 0 || ny >= mp.size) continue;

            Plant p = mp.plants[ny][nx];
            if (p == null || p.UI == null) continue;   //已经死掉的（含刚死的那株）跳过

            candidates.Add(p);
        }

        //随机挑不重复的 GrowCount 株（逐个随机取下标再移除），不足就有多少长多少
        int pick = Mathf.Min(GrowCount, candidates.Count);
        for (int i = 0; i < pick; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Plant target = candidates[index];
            candidates.RemoveAt(index);

            //前面可能连锁弄死了
            if (target == null || target.UI == null) continue;

            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            target.WaterOnce(WaterSource.None, this);
        }
    }

    private static bool IsGrass(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Grass);
    }
}
