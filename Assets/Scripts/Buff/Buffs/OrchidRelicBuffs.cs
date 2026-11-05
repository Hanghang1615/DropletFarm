using UnityEngine;

/// <summary>
/// <b>混合养料增益</b>：<b>同时拥有滋养和娇贵</b>时，获取金币数 +2N（N = 层数）<br/>
/// <br/>
/// 这是一个<b>条件型光环</b>：条件不满足时贡献为 0（不会写进 <see cref="Plant.coin"/>），
/// 面板上也不会显示这一行（<see cref="TotalValue"/> 为 0）。<br/>
/// <br/>
/// 靠 <see cref="Buff.DependsOnOtherBuffs"/> 重算：宿主身上任何 Buff 增删 / 改层之后，
/// <see cref="BuffManager"/> 会自动再调一次 <see cref="ApplyToStats"/>。
/// </summary>
public class MixedFertilizerGainBuff : Buff
{
    /// <summary>每层给多少金币</summary>
    public const int CoinPerLayer = 2;

    /// <summary>当前实际生效的层数（条件不满足时为 0）</summary>
    private int applied;

    public MixedFertilizerGainBuff() : base(isBuff: true) { }

    /// <summary>效果取决于宿主身上的滋养 / 娇贵层数</summary>
    public override bool DependsOnOtherBuffs => true;

    /// <summary>条件不满足时是 0 → 面板不显示这一行</summary>
    public override int TotalValue => applied;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献
        owner.coin.Remove(DataLayer.PostMulAdd, this);
        applied = 0;

        if (stack <= 0) return;
        if (owner.buffs == null) return;

        //必须同时有滋养和娇贵
        if (!owner.buffs.Has(BuffType.Nutrient)) return;
        if (!owner.buffs.Has(BuffType.Delicate)) return;

        applied = stack;
        owner.coin.Add(DataLayer.PostMulAdd, this, CoinPerLayer * applied);
    }

    public override void ClearStats(Plant owner)
    {
        applied = 0;
        owner?.coin.Remove(DataLayer.PostMulAdd, this);
    }

    public override string GetPanelText(int totalLayers)
        => $"混合养料({totalLayers})：同时拥有滋养和娇贵时获取金币数+{CoinPerLayer * totalLayers}";
}

/// <summary>
/// <b>珍贵标本增益</b>：宿主每有 3 层娇贵，获取金币数 +1（N 层 = +N）<br/>
/// <br/>
/// 「3 层换 1 金币」用整数除法向下取整：5 层娇贵 → +1，6 层 → +2。<br/>
/// 层数是<b>实时</b>的：娇贵掉落 / 被黄蝉兰减半 / 辐射互换之后都会自动重算
/// （<see cref="Buff.DependsOnOtherBuffs"/> + <c>BuffManager.RefreshDependentStats</c>）。
/// </summary>
public class PreciousSpecimenGainBuff : Buff
{
    /// <summary>多少层娇贵换 1 金币</summary>
    public const int DelicatePerCoin = 3;

    /// <summary>当前实际写进 coin 的金币数</summary>
    private int applied;

    public PreciousSpecimenGainBuff() : base(isBuff: true) { }

    /// <summary>效果取决于宿主身上的娇贵层数</summary>
    public override bool DependsOnOtherBuffs => true;

    /// <summary>当前真正加了多少金币（0 → 面板不显示这一行）</summary>
    public override int TotalValue => applied;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献
        owner.coin.Remove(DataLayer.PostMulAdd, this);
        applied = 0;

        if (stack <= 0) return;
        if (owner.buffs == null) return;

        int delicate = owner.buffs.GetStack(BuffType.Delicate);
        if (delicate <= 0) return;

        int coins = (delicate / DelicatePerCoin) * stack;
        if (coins <= 0) return;

        applied = coins;
        owner.coin.Add(DataLayer.PostMulAdd, this, applied);
    }

    public override void ClearStats(Plant owner)
    {
        applied = 0;
        owner?.coin.Remove(DataLayer.PostMulAdd, this);
    }

    public override string GetPanelText(int totalLayers)
        => $"珍贵标本({totalLayers})：每{DelicatePerCoin}层娇贵获取金币数+1（当前+{applied}）";
}
