using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 死亡证明：金色品质，价格60，唯一<br/>
/// <b>草类植物死亡时，33% 概率把自身获取金币值（基础 coin）加给上下左右 4 格随机一株植物</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「死亡」= <see cref="PlantDeathEventArgs"/>，覆盖除草剂铲除、灾难致死、被顶替、自己枯死等，
///   与小草回收站口径一致。<br/>
/// - 范围是**上下左右 4 格**（用户指定），加的是**基础 coin**。<br/>
/// - 周围 4 格没有别的植物：**什么都不发生**（33% 掷中也不算，也不会改给玩家钱包）。<br/>
/// - 自身已经进入销毁流程，所以死亡事件里它的 `x` / `y` **仍然有效**
///   （RemovePlant 是「先 Destroy 再清网格」），可以直接用坐标取邻居。<br/>
/// - 给目标加钱可能连锁弄死它（狗尾草金币变化会检查），所以刷 UI 一律用 `?.`。
/// </summary>
public class DeathCertificateRelic : Relic
{
    /// <summary>触发概率（0~1）</summary>
    private const float TriggerChance = 0.33f;

    public DeathCertificateRelic() : base(RelicType.DeathCertificate, "死亡证明", 60, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description =>
        $"草类植物死亡时，{Mathf.RoundToInt(TriggerChance * 100)}%概率将其获取金币值加给四周随机1株植物。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
    }

    private void OnPlantDeath(PlantDeathEventArgs e)
    {
        Plant dead = e.plant;
        if (dead == null) return;

        //必须是草类
        if (dead.SpecialNames == null || !dead.SpecialNames.Contains(SpecialName.Grass)) return;

        if (Random.value >= TriggerChance) return;

        //死亡时宠物自身的 coin 仍是原值（Destroy 只置空 UI，不清数据）
        int value = dead.coin.Value();
        if (value <= 0) return;

        //注意：此时 dead.UI 已经是 null，不能用 Get4Neighbors 之外的存活判断，
        //但 dead.x / dead.y 仍然有效（RemovePlant 先 Destroy、后清网格）
        List<Plant> targets = new();

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        int size = mp.size;
        int dx0 = dead.x;
        int dy0 = dead.y;

        //上下左右 4 格
        if (dy0 > 0) AddAlive(mp, dx0, dy0 - 1, dead, targets);
        if (dy0 < size - 1) AddAlive(mp, dx0, dy0 + 1, dead, targets);
        if (dx0 > 0) AddAlive(mp, dx0 - 1, dy0, dead, targets);
        if (dx0 < size - 1) AddAlive(mp, dx0 + 1, dy0, dead, targets);

        if (targets.Count == 0) return;   //周围没人：什么都不发生

        Plant receiver = targets[Random.Range(0, targets.Count)];

        receiver.coin.baseValue += value;
        receiver.UI?.UpdateInfos();       //可能被金币变化连锁弄死了
    }

    /// <summary>
    /// 把某格上的存活植物收进候选（排除自己）
    /// </summary>
    private static void AddAlive(MainPlaying mp, int x, int y, Plant exclude, List<Plant> output)
    {
        Plant p = mp.plants[y][x];
        if (p == null || p.UI == null) return;
        if (p == exclude) return;

        output.Add(p);
    }
}
