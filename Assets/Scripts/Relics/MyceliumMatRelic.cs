using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 菌毯：绿色品质，价格15，唯一<br/>
/// 植物生长时，若不是玩家浇水，其上下左右4格随机 1 株蘑菇类植物有 40% 概率生长1次<br/>
/// <br/>
/// ⚠️ 菌毯自己给的那次生长也是「非玩家浇水」，按需求**不再触发菌毯**：<br/>
/// 用 `granting` 标记包住 WaterOnce，嵌套的 PlantGrew 回调看到标记直接返回，
/// 天然不会递归、也不需要深度上限。
/// </summary>
public class MyceliumMatRelic : Relic
{
    /// <summary>
    /// 触发概率
    /// </summary>
    private const float TriggerChance = 0.4f;

    /// <summary>
    /// 是否正在给菌毯自己的那次生长（防止自我连锁）
    /// </summary>
    private bool granting;

    public MyceliumMatRelic() : base(RelicType.MyceliumMat, "菌毯", 15, Rarity.Green, isUnique: true)
    {

    }

    public override string Description => $"植物生长时，若不是玩家浇水，其上下左右4格随机1株蘑菇类植物有{TriggerChance * 100f:F0}%概率生长1次。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantGrewEventArgs>(OnPlantGrew);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantGrewEventArgs>(OnPlantGrew);
        granting = false;
    }

    /// <summary>
    /// 有植物生长（非玩家浇水）：随机让一株蘑菇邻居也长一次
    /// </summary>
    private void OnPlantGrew(PlantGrewEventArgs e)
    {
        //玩家手动浇水不算
        if (e.isPlayerWater) return;

        //菌毯自己造成的那次生长不再触发菌毯
        if (granting) return;

        Plant grown = e.plant;
        if (grown == null || grown.UI == null) return;

        if (Random.value >= TriggerChance) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //上下左右4格里的蘑菇类植物
        List<Plant> mushrooms = new();

        int[][] dir4 = new int[][]
        {
            new int[] { 0, -1 },
            new int[] { 0, 1 },
            new int[] { -1, 0 },
            new int[] { 1, 0 },
        };

        foreach (var dir in dir4)
        {
            int nx = grown.x + dir[0];
            int ny = grown.y + dir[1];
            if (nx < 0 || nx >= mp.size || ny < 0 || ny >= mp.size) continue;

            Plant p = mp.plants[ny][nx];
            if (p == null || p.UI == null) continue;
            if (p.SpecialNames == null || !p.SpecialNames.Contains(SpecialName.Mushroom)) continue;

            mushrooms.Add(p);
        }

        if (mushrooms.Count == 0) return;

        Plant target = mushrooms[Random.Range(0, mushrooms.Count)];

        granting = true;
        try
        {
            //不算玩家浇水，走 WaterOnce 共用「否决 / 30次上限 / 成熟」逻辑
            target.WaterOnce(false, this);
        }
        finally
        {
            granting = false;
        }
    }
}
