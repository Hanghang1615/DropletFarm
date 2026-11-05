/// <summary>
/// 沙果增益：<c>生长值减少(层数)</c><br/>
/// 由沙果给自己施加（<b>层数 = 本行果类株数，含自己</b>），场地一变就按差值重算。<br/>
/// <br/>
/// <b>成长值保底 1</b> 由 <see cref="Data.minValue"/> 保证（<see cref="Plant.growthTime"/> 构造时设为 1），
/// 所以这里直接把负层写进加成层即可，不需要再手动夹。
/// </summary>
public class SandFruitGainBuff : AuraBuff
{
    public SandFruitGainBuff() : base(isBuff: true) { }

    protected override int growthDeltaPerLayer => -1;
    protected override int coinDeltaPerLayer => 0;

    public override string GetPanelText(int totalLayers)
        => $"沙果增益({totalLayers})：生长值减少{totalLayers}";
}
