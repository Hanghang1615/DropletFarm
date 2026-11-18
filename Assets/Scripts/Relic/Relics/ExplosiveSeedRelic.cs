using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 爆炸种子：蓝色品质，价格35，唯一，草流派<br/>
/// <b>场上植物成熟时，额外成熟 2 次，随后死亡（每天最多触发 5 次）</b><br/>
/// <br/>
/// 细节：<br/>
/// - <b>每日上限的存在原因</b>：野草（成熟繁殖）+ 腐殖土（死亡让四格生长）+ 出生证明（新草出现全场生长）
///   与本遗物可以构成不收敛循环：爆炸腾格子→野草继续繁殖→脉冲把新草催熟→再炸。
///   每日成熟上限挡不住它（上限跟着植物实例走，炸死换的新草会归零），所以在本遗物上加硬上限。<br/>
/// - 计数在<b>真正结算爆炸时</b>才扣（不是入队时），被叶子伞/免死挡下、或植物提前死了都不算一次。<br/>
/// - 次数用完后<b>不再给新植物挂 buff</b>（避免白占描述）；第二天开始时重置并给场上缺 buff 的植物补挂。<br/>
/// - 效果做成挂在植物身上的 <see cref="BuffType.ExplosiveSeed"/>（来源 = 本遗物），
///   生命周期同「黄金草」：买下时场上已有植物立即补挂，之后新出现的植物通过
///   <see cref="PlantPlantedEventArgs"/> 补挂，卖掉遗物时 <see cref="BuffManager.RemoveAllFrom"/> 一次撤销。<br/>
/// - <b>额外的那 2 次成熟不会再触发本效果</b>：进队列前先把 buff 摘掉，
///   重入的成熟事件在「这株没有 buff」这一步就被挡下了，不需要额外的全局开关。<br/>
/// - <b>结算延迟一帧</b>（同小草回收站生成幽灵的惯例）：成熟事件是在 <see cref="Plant.Maturing"/>
///   **末尾**发布的，重写 Maturing 的植物（蘑菇妈妈/昙花等）在事件之后还有自己的收尾代码，
///   在事件里同步杀它会让那些代码跑在尸体上；延迟到下一帧时整条成熟链已走完，
///   「第一次成熟后植物是否已死」（孢子/死亡草连锁等特例）也能准确判定——已死则作废。<br/>
/// - 最后的死亡走 <see cref="MainPlaying.RemovePlant"/>，所以<b>叶子伞替死、塑料植物免死照常生效</b>
///   （被挡下时植物留在场上，buff 已经消耗掉了，下次成熟不再触发）。<br/>
/// - 每日成熟上限（<see cref="Plant.MatureLimitPerDay"/>）在 <c>Maturing()</c> 内部自带拦截，
///   额外成熟同样受它约束，不需要在这里重复判。
/// </summary>
public class ExplosiveSeedRelic : Relic
{
    /// <summary>额外成熟几次</summary>
    private const int ExtraMatureTimes = 2;

    /// <summary>每天最多触发几次爆炸（防野草+腐殖土+出生证明的无限循环）</summary>
    private const int MaxTriggersPerDay = 5;

    /// <summary>今天已经触发了几次（在真正结算爆炸时 +1，每天开始重置）</summary>
    private int triggersToday;

    /// <summary>本批成熟且带 buff、等下一帧结算的植物（同一株只进一次）</summary>
    private readonly HashSet<Plant> pending = new();

    /// <summary>结算协程是否在跑（防止重复开）</summary>
    private bool routineRunning;

    public ExplosiveSeedRelic() : base(RelicType.ExplosiveSeed, "爆炸种子", 35, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description =>
        $"场上植物成熟时，额外成熟{ExtraMatureTimes}次，随后死亡（今日剩余{Mathf.Max(0, MaxTriggersPerDay - triggersToday)}次）。";

    public override void Activate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        agg.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        pending.Clear();
        routineRunning = false;
        triggersToday = 0;

        //买下时：场上已有植物立即挂上 buff
        GrantBuffToAll();
    }

    public override void Deactivate()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<PlantPlantedEventArgs>(OnPlantPlanted);
        agg.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);

        //卖掉遗物：撤销 buff + 丢弃未结算队列（正在跑的协程会发现队列空，自然退出）
        ForEachLiving(p => p.buffs.RemoveAllFrom(this));
        pending.Clear();
        triggersToday = 0;
    }

    /// <summary>新的一天：重置当日计数，并给场上缺 buff 的植物补挂</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        triggersToday = 0;

        GrantBuffToAll();

        //计数器归零不需要主动刷 UI：遗物 Tooltip 是悬停时才现读 Description（见 RelicUIControl.OnPointerEnter）
    }

    /// <summary>给场上所有还没挂 buff 的存活植物补挂（今日次数已用完则不挂）</summary>
    private void GrantBuffToAll()
    {
        if (triggersToday >= MaxTriggersPerDay) return;

        ForEachLiving(p =>
        {
            //已经有就不重复加
            if (p.buffs.GetStack(BuffType.ExplosiveSeed, this) > 0) return;

            p.buffs.Add(BuffType.ExplosiveSeed, this, 1);
        });
    }

    /// <summary>
    /// 新种下（含原地替换、灾难变形、野草繁殖、幽灵草）的植物也要挂 buff
    /// </summary>
    private void OnPlantPlanted(PlantPlantedEventArgs e)
    {
        Plant p = e.plant;
        if (p == null || p.UI == null) return;

        //今日次数用完了：不再挂（不然只是白挂一个永远不结算的 buff）
        if (triggersToday >= MaxTriggersPerDay) return;

        //已经有就不重复加（同一株被连续两次「种下」事件时，层数不该累加）
        if (p.buffs.GetStack(BuffType.ExplosiveSeed, this) > 0) return;

        p.buffs.Add(BuffType.ExplosiveSeed, this, 1);
    }

    /// <summary>
    /// 有植物成熟：带本 buff 的那一株摘掉 buff、排队等下一帧结算
    /// </summary>
    private void OnPlantMaturing(PlantMaturingEventArgs e)
    {
        Plant p = e.plant;
        if (p == null || p.buffs == null) return;

        //这株没挂 buff（没买到过、或已经消耗掉了）：不管 —— 这同时是重入保护
        if (p.buffs.GetStack(BuffType.ExplosiveSeed, this) <= 0) return;

        //先摘掉 buff：额外成熟里再发布的成熟事件会在这一步被挡下
        p.buffs.RemoveAllFrom(this);

        pending.Add(p);

        if (!routineRunning)
        {
            var mp = MainPlaying.Instance;
            if (mp == null) return;

            routineRunning = true;
            mp.StartCoroutine(ProcessPending());
        }
    }

    /// <summary>
    /// 下一帧：整条成熟链（含发布点之后的植物自身收尾代码）已走完，逐株结算「额外成熟 → 死亡」
    /// </summary>
    private IEnumerator ProcessPending()
    {
        yield return null;

        try
        {
            //while 而不是单轮：结算过程中连锁让别人成熟入队，要一并消化
            //UI == null = 遗物已被卖掉/移除：立即停止，不再额外成熟或杀植物
            while (pending.Count > 0 && UI != null)
            {
                List<Plant> batch = new(pending);
                pending.Clear();

                foreach (Plant p in batch)
                {
                    //第一次成熟后植物已经死了（孢子/彼岸花成熟即死、被死亡草连锁等特例）：
                    //额外成熟与死亡全部作废
                    if (p == null || p.UI == null) continue;

                    //今日次数用完了：这株不再爆炸（buff 已消耗，明天重新挂）
                    if (triggersToday >= MaxTriggersPerDay) continue;

                    //真正结算一次爆炸才扣名额（被挡下/提前死了不算）
                    triggersToday++;

                    //额外成熟 ExtraMatureTimes 次
                    for (int i = 0; i < ExtraMatureTimes; i++)
                    {
                        //上一次额外成熟可能已经让它死了
                        if (p.UI == null) break;

                        p.Maturing();
                    }

                    //随后死亡：走标准移除流程，叶子伞替死 / 塑料植物免死照常生效
                    if (p.UI != null)
                    {
                        MainPlaying.Instance.RemovePlant(p);
                    }
                }
            }
        }
        finally
        {
            pending.Clear();
            routineRunning = false;
        }
    }

    /// <summary>
    /// 遍历场上所有存活植物（先快照：挂/撤 buff 会连锁引发成熟甚至死亡）
    /// </summary>
    private static void ForEachLiving(System.Action<Plant> action)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        List<Plant> snapshot = new();
        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                snapshot.Add(p);
            }
        }

        for (int i = 0; i < snapshot.Count; i++)
        {
            Plant p = snapshot[i];
            if (p == null || p.UI == null) continue;   //前面的加/撤可能连锁弄死了

            action(p);
        }
    }
}
