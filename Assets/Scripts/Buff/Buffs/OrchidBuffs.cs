using UnityEngine;

/// <summary>
/// 兰类植物的两个基础 Buff 的公共基类<br/>
/// <br/>
/// 它们<b>不改任何数值</b>（不碰 <see cref="Plant.coin"/> / <see cref="Plant.growthTime"/>），
/// 只是挂在植物身上的「状态标记」：<br/>
/// · 滋养 = 存着几次成长，等日结兑现；<br/>
/// · 娇贵 = 一个会被成长消耗掉的累赘。<br/>
/// <br/>
/// 所以这里把 <see cref="ApplyToStats"/> / <see cref="ClearStats"/> 都做成空实现，
/// 避免继承 <see cref="AuraBuff"/> 时让阅读者误以为它有数值修正。
/// </summary>
public abstract class OrchidMarkerBuff : Buff
{
    protected OrchidMarkerBuff(bool isBuff) : base(isBuff) { }

    /// <summary>净层数（面板是否显示、层数汇总都用它）</summary>
    public override int TotalValue => stack < 0 ? -stack : stack;

    /// <summary>没有数值效果：留空</summary>
    public override void ApplyToStats(Plant owner) { }

    /// <summary>没有数值效果：留空</summary>
    public override void ClearStats(Plant owner) { }
}

/// <summary>
/// <b>滋养</b>：每天开始时成长(层数)次，随后层数清空<br/>
/// <br/>
/// <b>层数就是「存了几次成长」</b>，不参与任何乘区计算。<br/>
/// 日结时机由 <see cref="MainPlaying.OneDayStart"/> → <see cref="BuffManager.NotifyDayStart"/> 驱动。
/// </summary>
public class NutrientBuff : OrchidMarkerBuff
{
    public NutrientBuff() : base(isBuff: true) { }

    public override void OnDayStart(Plant owner)
    {
        if (owner == null || owner.UI == null) return;

        int times = stack;
        if (times <= 0) return;

        //先整条撤掉（层数清零），避免成长连锁里又被读到、重复兑现
        //⚠ 这里不能用 owner.buffs.Remove(type, times)：成长会连锁加减层数，按次数扣不干净
        owner.buffs.RemoveAll(type);

        for (int i = 0; i < times; i++)
        {
            //成长可能连锁成熟 / 死亡，每一层都要重新确认宿主还在
            if (owner.UI == null) return;

            //「滋养」专属来源：不算玩家浇水，也区别于蘑菇浇水
            owner.WaterOnce(WaterSource.Nutrient);
        }
    }

    public override string GetPanelText(int totalLayers)
        => $"滋养({totalLayers})：每天开始时生长{totalLayers}次,随后清空层数";
}

/// <summary>
/// <b>娇贵</b>：无特殊效果；每次成长有概率减少 1 层<br/>
/// <br/>
/// 用来消耗「滋养」的层数 —— 植物越娇贵，越难把滋养留到第二天。<br/>
/// <br/>
/// 掉层概率分两档（<b>每次现算、不缓存</b>，所以买下 / 卖掉兰花土都会立即生效）：<br/>
/// · 普通浇水（玩家 / 蘑菇等）：默认 75%，持有遗物「兰花土」时降至 40%；<br/>
/// · 滋养浇水：默认 10%，持有兰花土时降至 5%。
/// </summary>
public class DelicateBuff : OrchidMarkerBuff
{
    /// <summary>普通浇水的掉层概率（75%）</summary>
    public const float BaseLoseChance = 0.75f;

    /// <summary>持有遗物「兰花土」时的普通浇水掉层概率（40%）</summary>
    public const float OrchidSoilLoseChance = 0.4f;

    /// <summary>滋养浇水的掉层概率（10%）</summary>
    public const float NutrientLoseChance = 0.1f;

    /// <summary>持有遗物「兰花土」时的滋养浇水掉层概率（5%）</summary>
    public const float OrchidSoilNutrientLoseChance = 0.05f;

    public DelicateBuff() : base(isBuff: false) { }

    /// <summary>
    /// 当前实际生效的<b>普通浇水</b>掉层概率（已夹到 0~1）<br/>
    /// <b>不缓存、不存静态</b>：直接问「遗物栏里有没有兰花土」，
    /// 这样卖遗物 / 换局都自动回到 75%，也不会出现静态变量跨局泄漏。
    /// </summary>
    public static float ChanceFor(Plant owner)
    {
        var mp = MainPlaying.Instance;
        float chance = BaseLoseChance;

        if (mp != null && mp.IsRelicOwned(RelicType.OrchidSoil)) chance = OrchidSoilLoseChance;

        return Mathf.Clamp01(chance);
    }

    /// <summary>当前实际生效的<b>滋养浇水</b>掉层概率（已夹到 0~1）</summary>
    public static float NutrientChanceFor(Plant owner)
    {
        var mp = MainPlaying.Instance;
        float chance = NutrientLoseChance;

        if (mp != null && mp.IsRelicOwned(RelicType.OrchidSoil)) chance = OrchidSoilNutrientLoseChance;

        return Mathf.Clamp01(chance);
    }

    public override void OnOwnerGrew(Plant owner, WaterSource water)
    {
        if (owner == null || owner.UI == null) return;
        if (stack <= 0) return;

        //滋养浇水也掉层，只是概率低一档（10% / 兰花土 5%）
        float chance = water.isNutrientWater ? NutrientChanceFor(owner) : ChanceFor(owner);

        if (Random.value >= chance) return;

        //按类型减 1 层（本类型通常只有一条来源记录，减的就是自己）
        owner.buffs.Remove(type, 1);
    }

    public override string GetPanelText(int totalLayers)
        => $"娇贵({totalLayers})：普通浇水时{Mathf.RoundToInt(ChanceFor(owner) * 100)}%、滋养浇水时{Mathf.RoundToInt(NutrientChanceFor(owner) * 100)}%概率失去1层";
}
