/// <summary>
/// 蛋黄果增益：<c>获取金币数增加(层数×1)</c><br/>
/// 由蛋黄果给自己施加（场上其他果类每成熟若干次就叠 1 层），<b>每天结束时</b>由蛋黄果自己清空。<br/>
/// <br/>
/// 维持到日结而不是次日开始时清理：后者的话，第二天开始前别的植物一套成熟连锁下来，
/// 蛋黄果还能再吃一次昨天的加成。
/// </summary>
public class EggYolkFruitGainBuff : AuraBuff
{
    public EggYolkFruitGainBuff() : base(isBuff: true) { }

    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;

    public override string GetPanelText(int totalLayers)
        => $"蛋黄果增益({totalLayers})：获取金币数增加{totalLayers}";
}
