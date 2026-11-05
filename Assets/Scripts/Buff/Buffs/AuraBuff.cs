/// <summary>
/// 光环类 Buff 的公共基类：往「成长值」和/或「金币」的乘区后加法里写带符号的层数<br/>
/// <br/>
/// 子类只需要声明三项：<see cref="growthDeltaPerLayer"/>、<see cref="coinDeltaPerLayer"/>、
/// <see cref="GetPanelText"/>。<br/>
/// <br/>
/// <b>成长值保底 1</b> 由 <see cref="Data.minValue"/> 保证（<see cref="Plant.growthTime"/> 构造时设为 1），
/// 所以直接在加成层里写负数也不会把植物压成「永远立即成熟」。
/// </summary>
public abstract class AuraBuff : Buff
{
    protected AuraBuff(bool isBuff) : base(isBuff) { }

    /// <summary>每层对成长值的修正（负=减少=更容易成熟）</summary>
    protected abstract int growthDeltaPerLayer { get; }

    /// <summary>每层对金币的修正</summary>
    protected abstract int coinDeltaPerLayer { get; }

    /// <summary>
    /// 净贡献的绝对值（面板是否显示、层数汇总都用它）<br/>
    /// 光环都是「每层固定幅度」，所以取层数的绝对值即可
    /// </summary>
    public override int TotalValue => stack < 0 ? -stack : stack;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献，再按当前层数重新写
        if (growthDeltaPerLayer != 0)
        {
            owner.growthTime.Remove(DataLayer.PostMulAdd, this);
            owner.growthTime.Add(DataLayer.PostMulAdd, this, growthDeltaPerLayer * stack);
        }

        if (coinDeltaPerLayer != 0)
        {
            owner.coin.Remove(DataLayer.PostMulAdd, this);
            owner.coin.Add(DataLayer.PostMulAdd, this, coinDeltaPerLayer * stack);
        }
    }

    public override void ClearStats(Plant owner)
    {
        if (owner == null) return;

        //可能同时影响成长值和金币，两层都要清（基类默认只清金币）
        if (growthDeltaPerLayer != 0) owner.growthTime.Remove(DataLayer.PostMulAdd, this);
        if (coinDeltaPerLayer != 0) owner.coin.Remove(DataLayer.PostMulAdd, this);
    }
}
