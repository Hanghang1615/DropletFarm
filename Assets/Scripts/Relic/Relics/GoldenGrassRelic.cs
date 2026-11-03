using UnityEngine;

/// <summary>
/// 黄金草：蓝色品质，价格30<br/>
/// 草类植物获取的金币数加2<br/>
/// 买下时场上已有的草类立即生效，之后再买/生成的草类通过 PlantPlantedEventArgs 生效
/// </summary>
public class GoldenGrassRelic : Relic
{
    /// <summary>
    /// 每株草类植物增加的金币数
    /// </summary>
    private const int GrassCoinBonus = 2;

    public GoldenGrassRelic() : base(RelicType.GoldenGrass, "黄金草", 30, Rarity.Blue)
    {

    }

    public override string Description => $"草类植物获取的金币数加{GrassCoinBonus}。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;

        //之后种下的草类
        mp.eventAggregator.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);

        //场上已有的草类立即生效
        ApplyBonusToAll(mp, GrassCoinBonus);
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;

        mp.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);

        //卖掉遗物，已生效的加成要撤掉
        ApplyBonusToAll(mp, -GrassCoinBonus);
    }

    /// <summary>
    /// 新种下（含原地替换、灾难生成、野草繁殖）的草类也要吃加成
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        if (e.plant == null || !IsGrass(e.plant)) return;

        e.plant.relicCoinBonus += GrassCoinBonus;
        e.plant.UI?.UpdateInfos();
    }

    /// <summary>
    /// 遍历整个网格，给所有草类植物加减金币加成
    /// </summary>
    private static void ApplyBonusToAll(MainPlaying mp, int delta)
    {
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant plant = mp.plants[y][x];
                if (plant == null || !IsGrass(plant)) continue;

                plant.relicCoinBonus += delta;
                plant.UI?.UpdateInfos();
            }
        }
    }

    /// <summary>
    /// 是否草类植物
    /// </summary>
    private static bool IsGrass(Plant plant)
    {
        return plant.SpecialNames != null && plant.SpecialNames.Contains(SpecialName.Grass);
    }
}
