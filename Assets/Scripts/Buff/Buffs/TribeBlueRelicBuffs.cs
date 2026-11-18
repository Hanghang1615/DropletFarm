/// <summary>
/// <b>蘑菇年轮增益</b>：每层获取金币数 +1（来源 = 遗物「蘑菇年轮」）<br/>
/// <br/>
/// 标准 <see cref="AuraBuff"/> 数值型：上限（5 层）与每日重置都由遗物侧管理，
/// 本类只负责「层数 → 金币」的映射。
/// </summary>
public class MushroomRingGainBuff : AuraBuff
{
    public MushroomRingGainBuff() : base(isBuff: true) { }

    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;

    public override string GetPanelText(int totalLayers)
        => $"蘑菇年轮({totalLayers})：金币值+{totalLayers}";
}

/// <summary>
/// <b>奇异果增益</b>：获取金币数 ×1.5（乘区，1 层 = +50%）<br/>
/// <br/>
/// ⚠ 不走 <see cref="AuraBuff"/> 的加法层——那是 PostMulAdd（加法），
/// 而 +50% 必须是 <see cref="DataLayer.Mul"/> 乘区，所以直接继承 <see cref="Buff"/> 自己写。<br/>
/// 幂等：ApplyToStats 先摘自己再按层数写乘区；ClearStats 同步清乘区。
/// </summary>
public class StrangeFruitGainBuff : Buff
{
    /// <summary>每层的乘区百分比</summary>
    public const int MulPercentPerLayer = 50;

    public StrangeFruitGainBuff() : base(isBuff: true) { }

    /// <summary>面板显示用：净贡献 = 当前乘区百分比</summary>
    public override int TotalValue => stack * MulPercentPerLayer;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献，再按当前层数重写
        owner.coin.Remove(DataLayer.Mul, this);
        if (stack > 0) owner.coin.Add(DataLayer.Mul, this, stack * MulPercentPerLayer);
    }

    public override void ClearStats(Plant owner)
    {
        owner?.coin.Remove(DataLayer.Mul, this);
    }

    public override string GetPanelText(int totalLayers)
        => $"奇异果({totalLayers})：金币值×{(100 + totalLayers * MulPercentPerLayer) / 100f:0.##}";
}
