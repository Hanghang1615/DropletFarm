/// <summary>
/// <b>爆炸种子增益</b>：一个纯标记，表示「这株植物下次成熟时会额外成熟 2 次，随后死亡」<br/>
/// <br/>
/// <b>不改任何数值</b>（不碰 <see cref="Plant.coin"/> / <see cref="Plant.growthTime"/>），
/// 所以 <see cref="ApplyToStats"/> / <see cref="ClearStats"/> 都是空实现。<br/>
/// <br/>
/// <b>真正的结算在遗物 <see cref="ExplosiveSeedRelic"/> 里</b>（订阅 <see cref="PlantMaturingEventArgs"/>）：<br/>
/// 遗物是唯一持有事件订阅的一方，Buff 本身不订阅任何东西，
/// 因此「卖掉遗物」= <see cref="BuffManager.RemoveAllFrom"/> 一次撤销，不会留下野订阅。<br/>
/// <br/>
/// ⚠ <b><see cref="Buff.ClearOnMature"/> 必须保持 false</b>：
/// 若为 true，<see cref="Plant.Maturing"/> 里的 <c>ClearPerMatureBonuses()</c> 会在
/// <b>发布成熟事件之前</b>就把这层摘掉，遗物就再也收不到触发了。
/// </summary>
public class ExplosiveSeedBuff : Buff
{
    public ExplosiveSeedBuff() : base(isBuff: true) { }

    /// <summary>净层数（面板是否显示、层数汇总都用它）</summary>
    public override int TotalValue => stack < 0 ? -stack : stack;

    /// <summary>没有数值效果：留空</summary>
    public override void ApplyToStats(Plant owner) { }

    /// <summary>没有数值效果：留空</summary>
    public override void ClearStats(Plant owner) { }

    public override string GetPanelText(int totalLayers)
        => "爆炸种子：下次成熟时额外成熟2次，随后死亡";
}
