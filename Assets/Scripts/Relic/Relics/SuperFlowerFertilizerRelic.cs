using UnityEngine;

/// <summary>
/// 超级花肥：金色品质，价格50，唯一<br/>
/// <b>所有花类植物生长值 -1</b>（保底 1）<br/>
/// <br/>
/// 光环式效果，**持续跟随**：<br/>
/// - 买下时场上已有的花类立即生效；<br/>
/// - 之后新种下 / 变形成的花类也立即生效（订阅 PlantPlanted）；<br/>
/// - 卖掉遗物全部还原（订阅 Deactivate）；<br/>
/// - 季风 / 风滚草会换位，但花类判定不看位置，所以不需要订阅 PlantMoved。<br/>
/// <br/>
/// 实现要点：<br/>
/// - 加成全走 <see cref="BuffType.SuperFlowerFertilizerGain"/>（来源 = 本遗物，<b>每株花类固定 1 层</b>），
///   每层成长值 -1 写在 <see cref="SuperFlowerFertilizerGainBuff"/> 里；<br/>
/// - <b>成长值保底 1</b> 由 <see cref="Data.minValue"/> 保证（Plant 构造时设的），不需要手动夹；<br/>
/// - 减少成长值可能让**已有的水突然够用 → 立即成熟**（甚至成熟即死），
///   所以用 refreshing / dirty 做重入保护（刷新 UI / 成熟检查由 BuffManager 自己完成）。
/// </summary>
public class SuperFlowerFertilizerRelic : Relic
{
    /// <summary>
    /// 每株花类减少的成长值（数字只用于描述，实际值在 <see cref="SuperFlowerFertilizerGainBuff"/>）
    /// </summary>
    private const int GrowthReduce = 1;

    /// <summary>是否正在重算（减成长值可能连锁成熟/死亡，进而再次请求重算）</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    public SuperFlowerFertilizerRelic() : base(RelicType.SuperFlowerFertilizer, "超级花肥", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"所有花类植物生长值-{GrowthReduce}（最低为1）。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        //流派标签变了（「我全都要」「花之痴迷」补/撤花标签）也要重算
        agg.Subscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);

        Refresh();
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;
        if (mp != null)
        {
            var agg = mp.eventAggregator;
            agg.Unsubscribe<PlantPlantedEventArgs>(OnPlanted);
            agg.Unsubscribe<PlantDeathEventArgs>(OnPlantDeath);
            agg.Unsubscribe<PlantSpecialNameChangedEventArgs>(OnSpecialNameChanged);
        }

        //卖掉遗物：撤销本遗物施加的全部加成
        ForEachLivingPlant(p => p.buffs.RemoveAllFrom(this));
    }

    private void OnPlanted(PlantPlantedEventArgs e) => Refresh();

    private void OnSpecialNameChanged(PlantSpecialNameChangedEventArgs e) => Refresh();

    private void OnPlantDeath(PlantDeathEventArgs e) => Refresh();

    /// <summary>
    /// 重算全场花类的成长值减成（可反复调用，结果始终与当前场地一致）
    /// </summary>
    private void Refresh()
    {
        if (refreshing)
        {
            dirty = true;
            return;
        }

        refreshing = true;
        try
        {
            const int maxPass = 8;   //防御性上限，避免极端连锁死循环
            int pass = 0;

            do
            {
                dirty = false;
                RefreshOnce();
            } while (dirty && ++pass < maxPass);
        }
        finally
        {
            refreshing = false;
        }
    }

    private void RefreshOnce()
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                //是花类就该有 1 层（成长值 -1），不再是花类就该 0 层
                int want = IsFlower(p) ? 1 : 0;
                int have = p.buffs.GetStack(BuffType.SuperFlowerFertilizerGain, this);

                if (want == have) continue;

                p.buffs.Add(BuffType.SuperFlowerFertilizerGain, this, want - have);
            }
        }
    }

    private static bool IsFlower(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Flower);
    }
}
