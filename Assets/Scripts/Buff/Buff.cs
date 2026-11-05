using UnityEngine;

/// <summary>
/// Buff 基类<br/>
/// <br/>
/// <b>什么该做成 Buff：</b><br/>
/// · 下次成熟时的收益（成熟后清空）<br/>
/// · 次日重置的收益<br/>
/// · 因为某株植物 / 某个遗物 / 某个灾难存在才有的收益（来源没了就撤销）<br/>
/// <br/>
/// <b>什么<b>不</b>该做成 Buff：</b><br/>
/// 一次性、不可回退的改动（例如人参果在种下那一刻给周围果类 +1 金币，
/// 属于既成事实）——那种直接改 <see cref="Plant.coin"/> / <see cref="Plant.growthTime"/> 的
/// <c>baseValue</c> 即可，不需要 Buff。<br/>
/// <br/>
/// <b>关键约定：Buff 只往 <see cref="Data"/> 的加成层里写，绝不碰基础值。</b><br/>
/// 撤销时只需 <c>Data.RemoveAll(this)</c>，永远不会出现「先减到 0 再加回去变成 3」的问题。<br/>
/// <br/>
/// <b>层数可以是负数</b>，负层就是减益。
/// </summary>
public abstract class Buff
{
    /// <summary>Buff 类型</summary>
    public BuffType type;

    /// <summary>
    /// 效果持有者（被影响的那株植物）<br/>
    /// 由 <see cref="BuffManager"/> 填入，Buff 自身不要改它
    /// </summary>
    public Plant owner;

    /// <summary>
    /// 效果的施加者：遗物 / 灾难 / 植物 实例；null 表示「系统 / 无来源」<br/>
    /// 用 <see cref="BuffManager.RemoveAllFrom"/> 按它精确撤销
    /// </summary>
    public object source;

    /// <summary>层数，<b>可以为负</b>（负=减益）</summary>
    public int stack = 1;

    /// <summary>
    /// 这个 Buff 是增益还是减益——<b>构造时就定死</b>，不由层数正负决定<br/>
    /// （没有任何 Buff 会既当增益又当减益，所以不必在运行时靠层数反推）
    /// </summary>
    public readonly bool isBuff;

    protected Buff(bool isBuff)
    {
        this.isBuff = isBuff;
    }

    /// <summary>
    /// 本 Buff 净贡献的数值（面板要不要显示、层数汇总都用它）
    /// </summary>
    public abstract int TotalValue { get; }

    /// <summary>
    /// 是否在<b>宿主成熟一次后自动清空</b>（目前只有喇叭花增益是）<br/>
    /// 其它 Buff 一律为默认的 false：<b>只能由施加者主动撤销</b>
    /// （卖遗物 / 灾难结束 / 来源植物死亡 / 施加者自己日结时清）。
    /// </summary>
    public virtual bool ClearOnMature => false;

    /// <summary>
    /// <b>永恒</b>：<see cref="source"/> 死亡也不会被自动撤销（默认 false）<br/>
    /// <br/>
    /// 专给「永久加成」用（死亡草吞噬、人参果增益、彼岸花增益…）：数值一旦加上就属于宿主，
    /// 施加者死不死都不该把它抹掉。<br/>
    /// <br/>
    /// ⚠ 只是挡住 <see cref="BuffManager.RemoveDeadSources"/> 这一条自动清理；
    /// <b>该 Buff 依然可以被主动移除</b>（<see cref="BuffManager.Remove"/> /
    /// <see cref="BuffManager.RemoveAll"/> / <see cref="BuffManager.RemoveAllFrom"/> /
    /// <see cref="BuffManager.Clear"/> 都照常生效）。
    /// </summary>
    public virtual bool isEternal => false;

    /// <summary>
    /// 把当前 <see cref="stack"/> 同步到 <paramref name="owner"/> 的 <see cref="Data"/> 里<br/>
    /// <b>层数每变一次就会被调一次</b>，所以实现必须幂等：先 <c>RemoveAll(this)</c> 再 <c>Add</c>
    /// </summary>
    public abstract void ApplyToStats(Plant owner);

    /// <summary>
    /// 从 <paramref name="owner"/> 的 <see cref="Data"/> 里摘掉本 Buff 的全部贡献<br/>
    /// 默认按 <see cref="Data.RemoveAll"/> 清（三层一起摘）
    /// </summary>
    public virtual void ClearStats(Plant owner) => owner?.coin.RemoveAll(this);

    /// <summary>
    /// <b>每天开始时</b>由 <see cref="BuffManager.NotifyDayStart"/> 调一次<br/>
    /// （滋养这类「每天开始时做点什么」的 Buff 用；默认什么都不做）<br/>
    /// <br/>
    /// ⚠ 实现里如果要成长 / 移除 Buff，必须自己处理连锁（宿主可能当场成熟甚至死亡）。
    /// </summary>
    public virtual void OnDayStart(Plant owner) { }

    /// <summary>
    /// 宿主<b>成功生长一次</b>后由 <see cref="BuffManager.NotifyOwnerGrew"/> 调一次<br/>
    /// （娇贵这类「每次成长都可能掉层」的 Buff 用；默认什么都不做）
    /// </summary>
    /// <param name="water">本次生长的水来源（滋养浇水与其他的行为可以不同）</param>
    public virtual void OnOwnerGrew(Plant owner, WaterSource water) { }

    /// <summary>
    /// 本 Buff 的效果<b>取决于宿主身上其它 Buff 的层数</b>（如「珍贵标本」看娇贵层数）<br/>
    /// <br/>
    /// 为 true 时，<see cref="BuffManager"/> 会在<b>本植物任何 Buff 增删 / 改层之后</b>
    /// 重新调一次 <see cref="ApplyToStats"/>（见 <c>BuffManager.RefreshDependentStats</c>）。<br/>
    /// <b>这样写而不是订阅 <see cref="BuffAddedEventArgs"/>：</b>「辐射」那种静默互换不发事件，
    /// 订阅事件会漏掉。<br/>
    /// ⚠ 实现必须像其它 Buff 一样<b>幂等</b>（先 RemoveAll(this) 再按新值 Add）。
    /// </summary>
    public virtual bool DependsOnOtherBuffs => false;

    /// <summary>
    /// 在 Buff 面板上显示的一行文案（同类 Buff 的多个来源会合并成 <paramref name="totalLayers"/> 层）<br/>
    /// <b>每个 Buff 都覆写它</b>，写出玩家看得懂的效果说明
    /// </summary>
    public abstract string GetPanelText(int totalLayers);
}
