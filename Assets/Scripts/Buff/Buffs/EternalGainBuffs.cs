/// <summary>
/// <b>永恒增益</b>的公共基类：数值一旦加上就属于宿主，<b>施加者死不死都不影响</b>
/// （<see cref="Buff.isEternal"/> = true，不会被 <see cref="BuffManager.RemoveDeadSources"/> 清掉）。<br/>
/// <br/>
/// 面板文案直接用子类给的名字（这些名字本身就带后缀，比如「死亡草吞噬」「人参果增益」），
/// 所以这里不再自动补「增益 / 诅咒」。
/// </summary>
public abstract class EternalGainBuff : AuraBuff
{
    protected EternalGainBuff() : base(isBuff: true) { }

    /// <summary>永久加成：施加者死亡也不撤销</summary>
    public override bool isEternal => true;

    /// <summary>面板上显示的名字（含后缀，如「死亡草吞噬」）</summary>
    protected abstract string GainName { get; }

    public override string GetPanelText(int totalLayers)
    {
        //成长值和金币可能同时被改，拼成一句话
        string effect = "";

        if (growthDeltaPerLayer != 0)
        {
            //成长值越低越容易成熟，所以「减少」是好事
            effect = growthDeltaPerLayer < 0
                ? $"生长值减少{totalLayers * -growthDeltaPerLayer}"
                : $"生长值增加{totalLayers * growthDeltaPerLayer}";
        }

        if (coinDeltaPerLayer != 0)
        {
            if (effect.Length > 0) effect += "；";
            effect += $"获取金币数增加{totalLayers * coinDeltaPerLayer}";
        }

        return $"{GainName}({totalLayers})：{effect}";
    }
}

/// <summary>死亡草吞噬：场上每死一株植物，自身获取金币数 +1</summary>
public class DeathGrassConsumeBuff : EternalGainBuff
{
    protected override string GainName => "死亡草吞噬";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>人参果增益：果类植物获取金币数 +1</summary>
public class GinsengFruitGainBuff : EternalGainBuff
{
    protected override string GainName => "人参果增益";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>彼岸花增益：花类植物获取金币数 +2</summary>
public class SpiderLilyGainBuff : EternalGainBuff
{
    protected override string GainName => "彼岸花增益";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 2;
}

/// <summary>节节花成长：生长值 +1、获取金币数 +2</summary>
public class StepFlowerGainBuff : EternalGainBuff
{
    protected override string GainName => "节节花成长";
    protected override int growthDeltaPerLayer => 1;
    protected override int coinDeltaPerLayer => 2;
}

/// <summary>风滚草成长：获取金币数 +1</summary>
public class TumbleweedGainBuff : EternalGainBuff
{
    protected override string GainName => "风滚草成长";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>火焰花吞噬：获取金币数 +1（层数 = 烧毁植物当时的金币值）</summary>
public class FlameFlowerConsumeBuff : EternalGainBuff
{
    protected override string GainName => "火焰花吞噬";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>
/// 盼金莲增益：获取金币数 +1（层数 = 目标当前金币值 → 效果就是翻倍）<br/>
/// 例：目标当前 7 金币 → 加 7 层 → 总值变成 14。
/// </summary>
public class GoldenLotusGainBuff : EternalGainBuff
{
    protected override string GainName => "盼金莲增益";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>
/// 虎头兰增益：获取金币数 +N（N = 层数 = 成熟时的自身娇贵层数）<br/>
/// 虎头兰每次成熟都按当时娇贵层数叠一层，<b>可无限累计</b>，且<b>不消耗娇贵</b>。
/// </summary>
public class TigerHeadOrchidGainBuff : EternalGainBuff
{
    protected override string GainName => "虎头兰增益";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}
