/// <summary>
/// 灾难诅咒的公共基类：<b>文案里的名字直接用灾难名</b>，数值按「每层固定幅度」写进
/// <see cref="Plant.growthTime"/> / <see cref="Plant.coin"/> 的加成层。<br/>
/// <br/>
/// <b>来源 = 灾难实例</b>，灾难在 <c>End</c> 里调 <see cref="BuffManager.RemoveAllFrom"/>
/// （或每轮循环时调一次）就能精确撤销，所以灾难自己不用再记账、不用记「实际扣了多少」。
/// </summary>
public abstract class DisasterCurseBuff : AuraBuff
{
    protected DisasterCurseBuff() : base(isBuff: false) { }

    /// <summary>面板上显示的名字（= 灾难名）</summary>
    protected abstract string CurseName { get; }

    public override string GetPanelText(int totalLayers)
    {
        //成长值和金币可能同时被改，拼成一句话
        string effect = "";

        if (growthDeltaPerLayer != 0)
        {
            effect = growthDeltaPerLayer > 0
                ? $"生长值增加{totalLayers * growthDeltaPerLayer}"
                : $"生长值减少{totalLayers * -growthDeltaPerLayer}";
        }

        if (coinDeltaPerLayer != 0)
        {
            if (effect.Length > 0) effect += "；";
            effect += coinDeltaPerLayer > 0
                ? $"获取金币数增加{totalLayers * coinDeltaPerLayer}"
                : $"获取金币数减少{totalLayers * -coinDeltaPerLayer}";
        }

        return $"{CurseName}诅咒({totalLayers})：{effect}";
    }
}

/// <summary>贬值诅咒：获取金币数 -N（N = 层数）</summary>
public class DevaluationCurseBuff : DisasterCurseBuff
{
    protected override string CurseName => "贬值";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => -1;
}

/// <summary>合理密植诅咒：四周有邻居的植物获取金币数 -N（N = 0 或 1）</summary>
public class OvercrowdingCurseBuff : DisasterCurseBuff
{
    protected override string CurseName => "合理密植";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => -1;
}

/// <summary>
/// 萎靡诅咒：获取金币数<b>归 0</b><br/>
/// 不是固定幅度，所以这里不用 <see cref="AuraBuff"/> 的「每层差值」，而是覆写
/// <see cref="ApplyToStats"/>：先摘掉自己、再按「当前完整金币值」倒扣。<br/>
/// 层数只当开关用（1 = 生效，0 = 已归零）。
/// </summary>
public class WitherCurseBuff : DisasterCurseBuff
{
    protected override string CurseName => "萎靡";
    protected override int growthDeltaPerLayer => 0;

    /// <summary>不参与固定的每层差值（见 <see cref="ApplyToStats"/>）</summary>
    protected override int coinDeltaPerLayer => 0;

    /// <summary>
    /// 金币被别的 Buff 改动后要重新倒扣（否则「珍贵标本」「虎头兰增益」这类兰类光环
    /// 会在萎靡期间把金币加回去，植物看起来没被萎靡）
    /// </summary>
    public override bool DependsOnOtherBuffs => true;

    public override void ApplyToStats(Plant owner)
    {
        if (owner == null) return;

        //幂等：先摘掉自己上一次的贡献
        owner.coin.Remove(DataLayer.PostMulAdd, this);
        if (stack <= 0) return;

        //此时读到的就是「不含萎靡」的完整金币值，倒扣掉正好归 0
        //（coin 的 minValue = 0，所以不会变负数）
        int current = owner.coin.Value();
        if (current != 0) owner.coin.Add(DataLayer.PostMulAdd, this, -current);
    }

    /// <summary>
    /// <b>必须自己清金币</b>：<see cref="AuraBuff.ClearStats"/> 是按
    /// <see cref="coinDeltaPerLayer"/> 是否为 0 决定清不清的，而本类的
    /// <see cref="coinDeltaPerLayer"/> 恒为 0（层数不是固定幅度）。
    /// 不覆写的话 <see cref="ApplyToStats"/> 写进去的「-当前金币」会永久留在
    /// <see cref="Plant.coin"/> 的加成层里 —— 植物会一直保持 0 金币，而且每天都在多冻 2 株，
    /// 表现为「萎靡过了好几天还有一堆植物是 0 金币」。
    /// </summary>
    public override void ClearStats(Plant owner)
    {
        if (owner == null) return;

        owner.coin.Remove(DataLayer.PostMulAdd, this);
    }

    public override string GetPanelText(int totalLayers) => "萎靡诅咒：获取金币数归0";
}

/// <summary>嫉妒诅咒：生长值 +N（每天第一次成熟后 +1，次日还原）</summary>
public class EnvyCurseBuff : DisasterCurseBuff
{
    protected override string CurseName => "嫉妒";
    protected override int growthDeltaPerLayer => 1;
    protected override int coinDeltaPerLayer => 0;
}

/// <summary>虫灾诅咒：生长值 +N（每天随机一半植物 +1，次日还原）</summary>
public class InsectPlagueCurseBuff : DisasterCurseBuff
{
    protected override string CurseName => "虫灾";
    protected override int growthDeltaPerLayer => 1;
    protected override int coinDeltaPerLayer => 0;
}
