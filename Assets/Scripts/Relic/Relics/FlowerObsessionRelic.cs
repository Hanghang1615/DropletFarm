using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 花之痴迷：蓝色品质，价格40，唯一<br/>
/// 所有植物均被视为花类<br/>
/// 实现：给场上现有非花类植物补上花类标签，之后种下的通过植物种下事件补上<br/>
/// 卖掉遗物时会把自己补的标签撤掉（植物本身自带的花类标签不动）<br/>
/// <br/>
/// 标签变化后会发布 <see cref="PlantSpecialNameChangedEventArgs"/>，
/// 让黄金草/金针菇/超级花肥等<b>持续型</b>效果自己重算
/// （否则「先买黄金草、后买花之痴迷」时那株原本非草的植物会永远吃不到加成）。
/// </summary>
public class FlowerObsessionRelic : Relic
{
    /// <summary>
    /// 记录被本遗物补上花类标签的植物，卖掉遗物时只撤这些
    /// </summary>
    private readonly HashSet<Plant> taggedPlants = new();

    public FlowerObsessionRelic() : base(RelicType.FlowerObsession, "花之痴迷", 40, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description => "所有植物均被视为花类。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;

        //之后种下/生成的植物
        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        //植物死亡后从记录里移除，避免残留引用
        mp.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDied);

        //场上已有的植物立即生效
        if (mp.plants == null) return;

        List<Plant> changed = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                if (TagPlant(mp.plants[y][x])) changed.Add(mp.plants[y][x]);
            }
        }

        PublishChanged(changed);
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;

        mp.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        mp.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDied);

        //撤掉自己补的标签
        List<Plant> changed = new();

        foreach (var plant in taggedPlants)
        {
            if (plant == null || plant.SpecialNames == null) continue;

            plant.SpecialNames.Remove(SpecialName.Flower);
            plant.UI?.UpdateInfos();
            changed.Add(plant);
        }

        taggedPlants.Clear();

        //撤了标签，依赖流派的持续型效果要重算
        PublishChanged(changed);
    }

    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        if (!TagPlant(e.plant)) return;

        PublishChanged(new List<Plant> { e.plant });
    }

    private void OnPlantDied(PlantDeathEventArgs e)
    {
        if (e.plant != null) taggedPlants.Remove(e.plant);
    }

    /// <summary>
    /// 给植物补花类标签；本来就是花类的不会被记录，撤标签时也不会动它<br/>
    /// 返回是否真的改过（改过就要广播）
    /// </summary>
    private bool TagPlant(Plant plant)
    {
        if (plant == null || plant.SpecialNames == null) return false;

        //HashSet.Add 返回 false 说明本来就有花类标签
        if (!plant.SpecialNames.Add(SpecialName.Flower)) return false;

        taggedPlants.Add(plant);
        plant.UI?.UpdateInfos();
        return true;
    }

    /// <summary>广播「这些植物的流派标签被改过了」</summary>
    private static void PublishChanged(ICollection<Plant> changed)
    {
        if (changed == null || changed.Count == 0) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        PlantSpecialNameChangedEventArgs e = new() { plants = new List<Plant>(changed) };
        mp.eventAggregator.Publish(ref e);
    }
}
