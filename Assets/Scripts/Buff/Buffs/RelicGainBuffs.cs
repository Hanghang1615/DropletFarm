/// <summary>
/// 遗物增益的公共基类：<b>文案里的名字直接用遗物名</b>，数值按「每层固定幅度」写进
/// <see cref="Plant.growthTime"/> / <see cref="Plant.coin"/> 的加成层。<br/>
/// <br/>
/// <b>来源 = 遗物实例</b>，遗物在 <c>Deactivate</c> 里调 <see cref="BuffManager.RemoveAllFrom"/>
/// 就能一次撤销，所以遗物自己不用再记账。
/// </summary>
public abstract class RelicGainBuff : AuraBuff
{
    protected RelicGainBuff() : base(isBuff: true) { }

    /// <summary>面板上显示的名字（= 遗物名）</summary>
    protected abstract string RelicName { get; }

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

        return $"{RelicName}增益({totalLayers})：{effect}";
    }
}

/// <summary>黄金草增益：草类植物获取金币数 +N</summary>
public class GoldenGrassGainBuff : RelicGainBuff
{
    protected override string RelicName => "黄金草";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>金针菇增益：蘑菇类四周植物获取金币数 +N（N = 相邻蘑菇数）</summary>
public class EnokiMushroomGainBuff : RelicGainBuff
{
    protected override string RelicName => "金针菇";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>花海增益：被随机挑中的花类植物获取金币数 +N</summary>
public class FlowerSeaGainBuff : RelicGainBuff
{
    protected override string RelicName => "花海";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>巨大果实增益：果类植物成长值 +N、获取金币数 +2N</summary>
public class GiantFruitGainBuff : RelicGainBuff
{
    protected override string RelicName => "巨大果实";
    protected override int growthDeltaPerLayer => 1;
    protected override int coinDeltaPerLayer => 2;
}

/// <summary>发光果增益：全场所有植物获取金币数 +N（N = 场上果类株数）</summary>
public class GlowingFruitGainBuff : RelicGainBuff
{
    protected override string RelicName => "发光果";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>开心小花增益：花类植物获取金币数 +N（N = 累计触发次数）</summary>
public class HappyFlowerGainBuff : RelicGainBuff
{
    protected override string RelicName => "开心小花";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>优良果实增益：果类植物获取金币数 +N（N = 累计触发次数）</summary>
public class SuperiorFruitGainBuff : RelicGainBuff
{
    protected override string RelicName => "优良果实";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>茁壮成长增益：草类植物获取金币数 +N（N = 累计触发次数）</summary>
public class ThrivingGrowthGainBuff : RelicGainBuff
{
    protected override string RelicName => "茁壮成长";
    protected override int growthDeltaPerLayer => 0;
    protected override int coinDeltaPerLayer => 1;
}

/// <summary>超级花肥增益：花类植物成长值 -N</summary>
public class SuperFlowerFertilizerGainBuff : RelicGainBuff
{
    protected override string RelicName => "超级花肥";
    protected override int growthDeltaPerLayer => -1;
    protected override int coinDeltaPerLayer => 0;
}
