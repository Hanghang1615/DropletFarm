using UnityEngine;

/// <summary>
/// 幽灵草：白色品质，草类标签，售价1，成长值1，金币值1<br/>
/// <b>生成后的第二天结束时死亡</b>（生成当天算「明天」，第二天算「今天」）<br/>
/// <br/>
/// 细节：<br/>
/// - 唯一来源是遗物「小草回收站」：草类植物死亡时在其<b>原位置</b>长出。<br/>
/// - <b>带草标签</b>（用户 2026-11-16 指定，为了联动）：黄金草 / 腐殖土 / 出生证明 / 茁壮成长 /
///   吸水草根 / 死亡草 / 吸魂草等草类联动都认它。<br/>
/// - ⚠ 唯一的例外是「小草回收站」自己：它只响应<b>除幽灵草外</b>的草类死亡，
///   否则幽灵草每天到期死亡 → 又长出新幽灵草 → 无限产 1 金币 + 永久占格（死循环）。<br/>
/// - 白色 → 不进商店随机池（<see cref="PlantFactory"/> 的权重表只有绿/蓝/金），也不会被变异灾难挑中。<br/>
/// - 死亡走标准 <see cref="MainPlaying.RemovePlant"/>，所以叶子伞替死、塑料植物免死等规则照常生效。
/// </summary>
public class GhostGrassPlant : Plant
{
    /// <summary>
    /// 还剩几天死亡：生成当天 = 1（明天），新的一天开始时减到 0（今天）
    /// </summary>
    private int remainDay = 1;

    public GhostGrassPlant() : base(name: "幽灵草", PlantType.GhostGrass, growthTime: 1, coin: 1, price: 1, rarity: Rarity.White)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description =>
        $"成熟时获得{coin}金币。{(remainDay <= 0 ? "今天结束时死亡。" : "明天结束时死亡。")}";

    public override void Summon()
    {
        //每次被种下都重新计时（原地替换复用时也不会带着上一株的倒计时）
        remainDay = 1;

        var agg = MainPlaying.Instance.eventAggregator;
        agg.Subscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Subscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);
    }

    public override void Destroy()
    {
        var agg = MainPlaying.Instance.eventAggregator;
        agg.Unsubscribe<BeforeOneDayStartEventArgs>(OnBeforeDayStart);
        agg.Unsubscribe<BeforeOneDayEndEventArgs>(OnBeforeDayEnd);

        base.Destroy();
    }

    /// <summary>新的一天：倒计时进入「今天」</summary>
    private void OnBeforeDayStart(BeforeOneDayStartEventArgs args)
    {
        remainDay--;

        //描述里的「明天 / 今天」要跟着变
        UI?.UpdateInfos();
    }

    /// <summary>一天结束：倒计时已归零就死亡</summary>
    private void OnBeforeDayEnd(BeforeOneDayEndEventArgs args)
    {
        if (UI == null) return;
        if (remainDay > 0) return;

        MainPlaying.Instance.RemovePlant(this);
    }
}
