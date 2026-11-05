using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 风滚草：草类，绿色品质，价格8，成长值4，金币值5<br/>
/// 每天开始时，若周围四格有空地则移动到随机空地，并永久增加1金币值
/// </summary>
public class TumbleweedPlant : Plant
{
    public TumbleweedPlant() : base(name: "风滚草", PlantType.Tumbleweed, growthTime: 4, coin: 5, price: 8, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{coin}金币。每天开始时，若周围四格有空地则移动到随机空地，并永久增加1金币值。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
    }

    public override void Destroy()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnOneDayStart);
        base.Destroy();
    }

    /// <summary>
    /// 每天开始：周围四格有空地就滚过去，并永久+1金币值
    /// </summary>
    private void OnOneDayStart(AfterOneDayStartEventArgs e)
    {
        //连锁里可能已经被铲掉了（Destroy 会把 UI 置空）
        if (UI == null) return;

        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //收集上下左右四格中的空地
        int[] dx = { 0, 0, -1, 1 };
        int[] dy = { -1, 1, 0, 0 };

        List<(int x, int y)> emptyCells = new();

        for (int i = 0; i < 4; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];

            if (nx < 0 || nx >= mp.size || ny < 0 || ny >= mp.size) continue;
            if (mp.plants[ny][nx] == null) emptyCells.Add((nx, ny));
        }

        //周围没空地就不动，也不加金币
        if (emptyCells.Count == 0) return;

        var target = emptyCells[Random.Range(0, emptyCells.Count)];

        //只挪数据+UI，不走生成/销毁，所以不会触发种下/死亡事件
        List<(Plant plant, int x, int y)> moves = new()
        {
            (this, target.x, target.y)
        };

        if (!mp.MovePlants(moves)) return;

        //滚过去之后金币值永久 +1（Add 内部会刷 UI）
        buffs.Add(BuffType.TumbleweedGain, this, 1);
    }
}
