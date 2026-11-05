/// <summary>
/// 菟丝子诅咒：<c>生长值增加(层数)</c><br/>
/// 由菟丝子给上下左右 4 格植物施加，来源存在期间有效；挨着几株菟丝子就叠几层。<br/>
/// <b>成长值越高越难成熟，对被影响者是坏事，所以叫「诅咒」。</b>
/// </summary>
public class DodderCurseBuff : AuraBuff
{
    public DodderCurseBuff() : base(isBuff: false) { }

    protected override int growthDeltaPerLayer => 1;
    protected override int coinDeltaPerLayer => 0;

    public override string GetPanelText(int totalLayers)
        => $"菟丝子诅咒({totalLayers})：生长值增加{totalLayers}";
}
