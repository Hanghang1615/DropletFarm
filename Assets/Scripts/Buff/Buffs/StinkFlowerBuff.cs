/// <summary>
/// 臭臭花效果：<c>生长值减少(层数)；获取金币数减少(层数)</c><br/>
/// 由臭臭花给<b>上下左右 4 格</b>植物施加，来源存在期间有效；挨着几株臭臭花就叠几层。<br/>
/// <br/>
/// <b>成长值保底 1</b> 由 <see cref="Data.minValue"/> 保证（<see cref="Plant.growthTime"/> 构造时设为 1），
/// 所以这里直接把减益往加成层里写即可，不会把植物压成「永远立即成熟」。
/// </summary>
public class StinkFlowerBuff : Buff
{
    public StinkFlowerBuff() : base(isBuff: false) { }

    /// <summary>净减量（层数越大扣得越多）</summary>
    public override int TotalValue => stack;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献，再按当前层数重新扣
        owner.growthTime.Remove(DataLayer.PostMulAdd, this);
        owner.growthTime.Add(DataLayer.PostMulAdd, this, -stack);

        owner.coin.Remove(DataLayer.PostMulAdd, this);
        owner.coin.Add(DataLayer.PostMulAdd, this, -stack);
    }

    public override void ClearStats(Plant owner)
    {
        if (owner == null) return;

        //同时影响成长值和金币，两层都要清（基类默认只清金币）
        owner.growthTime.Remove(DataLayer.PostMulAdd, this);
        owner.coin.Remove(DataLayer.PostMulAdd, this);
    }

    public override string GetPanelText(int totalLayers)
        => $"臭臭花效果({totalLayers})：生长值减少{totalLayers}；获取金币数减少{totalLayers}";
}
