/// <summary>
/// 喇叭花增益：<c>下一场成熟时额外获得(层数)金币</c><br/>
/// 由喇叭花成熟时给周围 8 格花类植物施加，可叠加；成熟后自动清空。<br/>
/// <br/>
/// 实现方式：往「金币」的<b>乘区后加法</b>里加「层数」点数值——
/// 这样金币自身的加成都算完之后再追加，不会被乘区放大。
/// </summary>
public class TrumpetGainBuff : Buff
{
    public TrumpetGainBuff() : base(isBuff: true) { }

    public override int TotalValue => stack;

    /// <summary>下一场成熟后就失效</summary>
    public override bool ClearOnMature => true;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献，再按当前层数重新加
        owner.coin.Remove(DataLayer.PostMulAdd, this);
        owner.coin.Add(DataLayer.PostMulAdd, this, stack);
    }

    public override void ClearStats(Plant owner)
    {
        owner?.coin.Remove(DataLayer.PostMulAdd, this);
    }

    public override string GetPanelText(int totalLayers)
        => $"喇叭花增益({totalLayers})：下一次成熟时额外获得{totalLayers}金币";
}
