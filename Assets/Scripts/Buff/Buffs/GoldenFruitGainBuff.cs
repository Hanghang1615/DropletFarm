/// <summary>
/// 黄金果增益：<c>获取金币数增加(层数×3)</c><br/>
/// 由黄金果给上下左右 4 格的<b>果类植物</b>施加，来源存在期间有效；挨着几株黄金果就叠几层。<br/>
/// 每层 +3 金币，所以文案里括号是层数、后面的数字是层数×3。
/// </summary>
public class GoldenFruitGainBuff : AuraBuff
{
    /// <summary>每层增加的金币</summary>
    private const int CoinBonusPerLayer = 3;

    public GoldenFruitGainBuff() : base(isBuff: true) { }

    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => CoinBonusPerLayer;

    public override string GetPanelText(int totalLayers)
        => $"黄金果增益({totalLayers})：获取金币数增加{totalLayers * CoinBonusPerLayer}";
}
