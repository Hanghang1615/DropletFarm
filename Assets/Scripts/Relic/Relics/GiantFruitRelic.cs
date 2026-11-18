using UnityEngine;

/// <summary>
/// 巨大果实：绿色品质，价格15，<b>非唯一</b>（可多张，加成逐张叠加）<br/>
/// <b>果类植物生长值 +1、获取金币数 +2</b><br/>
/// <br/>
/// 光环式，**持续跟随**（与龙宫果一致）：<br/>
/// - 买下时场上已有的果类立即生效；<br/>
/// - 之后新种下/变形成的果类也立即生效（订阅 PlantPlanted）；<br/>
/// - 卖掉遗物全部还原；<br/>
/// - 季风/风滚草换位不影响（果类判定不看位置，所以不订阅 PlantMoved）。<br/>
/// <br/>
/// 实现要点：<br/>
/// - 加成全走 <see cref="BuffType.GiantFruitGain"/>（来源 = <b>本遗物实例</b>，每张遗物给每株果类固定 1 层），
///   每层修正值（成长值 +1、金币 +2）写在 <see cref="GiantFruitGainBuff"/> 里；<br/>
/// - <b>多张叠加天然正确</b>：BuffManager 按「类型+来源」分条记账，买两张就是两条 1 层记录，
///   面板按类型合并显示 2 层（成长 +2、金币 +4）；卖一张只 <c>RemoveAllFrom</c> 那一张自己的份额；<br/>
/// - 重算时按 <c>want - have</c> 调整层数（want 恒为 1，因为每张只管自己那一层）；<br/>
/// - `refreshing`/`dirty` 重入保护（加金币可能连锁弄死狗尾草 → 又触发重算）。
/// </summary>
public class GiantFruitRelic : Relic
{
    /// <summary>给果类增加的成长值（数字只用于描述，实际值在 <see cref="GiantFruitGainBuff"/>）</summary>
    private const int GrowthBonus = 1;

    /// <summary>给果类增加的金币（数字只用于描述，实际值在 <see cref="GiantFruitGainBuff"/>）</summary>
    private const int CoinBonus = 2;

    /// <summary>是否正在重算</summary>
    private bool refreshing;

    /// <summary>重算期间场地又变了：本轮结束后再算一次</summary>
    private bool dirty;

    public GiantFruitRelic() : base(RelicType.GiantFruit, "巨大果实", 15, Rarity.Green)
    {

    }

    public override string Description =>
        $"果类植物成长值+{GrowthBonus}、金币值+{CoinBonus}。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;
        if (mp == null) return;

        var agg = mp.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlanted);
        agg.Subscribe<PlantDeathEventArgs>(OnPlantDeath);
        //流派标签变了（「我全都要」补/撤果类标签）也要重算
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
    /// 重算全场果类加成（可反复调用，结果始终与当前场地一致）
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

                //是果类就该有 1 层，不再是果类就该 0 层
                int want = IsFruit(p) ? 1 : 0;
                int have = p.buffs.GetStack(BuffType.GiantFruitGain, this);

                if (want == have) continue;

                p.buffs.Add(BuffType.GiantFruitGain, this, want - have);
            }
        }
    }

    private static bool IsFruit(Plant p)
    {
        return p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Fruit);
    }
}
