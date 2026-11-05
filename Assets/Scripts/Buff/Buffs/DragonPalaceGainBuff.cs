/// <summary>
/// 龙宫果增益：<c>生长值减少(层数)</c><br/>
/// 由龙宫果给<b>场上所有果类植物（含自己）</b>施加，来源存在期间有效。<br/>
/// <b>成长值越低越容易成熟，对被影响者是好事，所以叫「增益」。</b>
/// </summary>
public class DragonPalaceGainBuff : AuraBuff
{
    public DragonPalaceGainBuff() : base(isBuff: true) { }

    protected override int growthDeltaPerLayer => -1;
    protected override int coinDeltaPerLayer => 0;

    public override string GetPanelText(int totalLayers)
        => $"龙宫果增益({totalLayers})：生长值减少{totalLayers}";
}
