using UnityEngine;

/// <summary>
/// 黄金草：蓝色品质，价格30<br/>
/// 草类植物获取的金币数加2<br/>
/// <br/>
/// 加成走 <see cref="BuffType.GoldenGrassGain"/>（来源 = 本遗物），
/// 买下时场上已有的草类立即生效，之后新种下的草类通过 <see cref="PlantPlantedEventArgs"/> 生效，
/// 卖掉遗物时 <see cref="BuffManager.RemoveAllFrom"/> 一次撤销。
/// </summary>
public class GoldenGrassRelic : Relic
{
    /// <summary>
    /// 每株草类植物增加的层数（1 层 = +1 金币）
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
        //「我全都要」「花之痴迷」补上/撤掉草标签后，原来不是草的植物也要跟着变
        mp.eventAggregator.Subscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        //场上已有的草类立即生效
        ForEachGrass(mp, p => p.buffs.Add(BuffType.GoldenGrassGain, this, GrassCoinBonus));
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;

        mp.eventAggregator.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        mp.eventAggregator.Unsubscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        //卖掉遗物：撤销本遗物施加的全部加成
        ForEachGrass(mp, p => p.buffs.RemoveAllFrom(this));
    }

    /// <summary>
    /// 新种下（含原地替换、灾难生成、野草繁殖）的草类也要吃加成
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        if (e.plant == null || !IsGrass(e.plant)) return;

        //Add 内部会刷新 UI 并检查「水够就成熟」，不需要额外处理
        e.plant.buffs.Add(BuffType.GoldenGrassGain, this, GrassCoinBonus);
    }

    /// <summary>
    /// 流派标签变了：重新算场上的草类<br/>
    /// 现在是草的补上，不再是草的撤掉（按 per-source 层数比对，不与别的黄金草实例互相干扰）
    /// </summary>
    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                int want = IsGrass(p) ? GrassCoinBonus : 0;
                int have = p.buffs.GetStack(BuffType.GoldenGrassGain, this);

                if (want == have) continue;

                p.buffs.Add(BuffType.GoldenGrassGain, this, want - have);
            }
        }
    }

    /// <summary>
    /// 遍历整个网格，对每株草类植物执行 <paramref name="action"/>
    /// </summary>
    private static void ForEachGrass(MainPlaying mp, System.Action<Plant> action)
    {
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant plant = mp.plants[y][x];
                if (plant == null || plant.UI == null || !IsGrass(plant)) continue;

                action(plant);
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
