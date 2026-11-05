using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeathGrassPlant : Plant
{
    public DeathGrassPlant() : base(name: "死亡草", PlantType.DeathGrass, growthTime: 3, coin: 2, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{coin}金币，周围8格所有草类植物死亡；种下后，场上每死亡一个植物，其获取金币数+1。";

    public override void Summon()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantDeathEventArgs>(OnAnyPlantDied);
    }

    public override void Destroy()
    {
        base.Destroy();
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnAnyPlantDied);
    }

    private void OnAnyPlantDied(PlantDeathEventArgs args)
    {
        // 防护：事件传来的植物为空直接跳过
        if (args.plant == null)
            return;

        // 自己已经进入销毁流程、即将被回收，就不用再改了
        if (UI == null) return;

        //场上每死一株植物，自身获取金币数永久 +1（Add 内部会刷 UI）
        buffs.Add(BuffType.DeathGrassConsume, this, 1);
    }

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();

        List<Plant> candidates = Get8Neighbors().FindAll(p => p != null && p.SpecialNames.Contains(SpecialName.Grass));
        if (candidates.Count > 0)
        {
            //先把列表快照下来再逐个清除：
            //每株草死亡都会触发其它效果（包括自己作为遗物/植物回调的连锁），
            //可能连带弄死后面还没处理的草，所以每个都要确认还活着
            foreach (Plant killTarget in candidates)
            {
                if (killTarget == null || killTarget.UI == null) continue;

                MainPlaying.Instance.RemovePlant(killTarget);
            }
        }

        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}
