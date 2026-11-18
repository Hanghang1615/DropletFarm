using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Buff 工厂：按 <see cref="BuffType"/> 创建 Buff 实例<br/>
/// <br/>
/// <b>每个 Buff 都是一个具体植物 / 遗物专属的效果</b>，所以具体行为（影响什么、文案）
/// 全部写在 <see cref="Buff"/> 子类里，这里只负责「类型 → 实例」的一一对应。<br/>
/// <br/>
/// 加一种新 Buff：① <see cref="BuffType"/> 加一项；② 在 <c>Buff/Buffs/</c> 下写一个
/// <see cref="Buff"/> 子类；③ 这里的 <see cref="Create"/> 加一个分支。
/// </summary>
public static class BuffFactory
{
    /// <summary>
    /// 按类型创建 Buff 实例（<b>不填 owner / source</b>，由 <see cref="BuffManager"/> 负责）<br/>
    /// 类型未定义或为 <see cref="BuffType.None"/> 时返回 null
    /// </summary>
    public static Buff Create(BuffType type)
    {
        switch (type)
        {
            case BuffType.TrumpetGain: return new TrumpetGainBuff();
            case BuffType.StinkFlowerEffect: return new StinkFlowerBuff();
            case BuffType.DodderCurse: return new DodderCurseBuff();
            case BuffType.DragonPalaceGain: return new DragonPalaceGainBuff();
            case BuffType.GoldenFruitGain: return new GoldenFruitGainBuff();
            case BuffType.EggYolkFruitGain: return new EggYolkFruitGainBuff();
            case BuffType.SandFruitGain: return new SandFruitGainBuff();
            case BuffType.Nutrient: return new NutrientBuff();
            case BuffType.Delicate: return new DelicateBuff();
            case BuffType.TigerOrchidGain: return new TigerHeadOrchidGainBuff();
            case BuffType.MixedFertilizerGain: return new MixedFertilizerGainBuff();
            case BuffType.PreciousSpecimenGain: return new PreciousSpecimenGainBuff();

            //遗物增益（来源 = 遗物实例）
            case BuffType.GoldenGrassGain: return new GoldenGrassGainBuff();
            case BuffType.EnokiMushroomGain: return new EnokiMushroomGainBuff();
            case BuffType.FlowerSeaGain: return new FlowerSeaGainBuff();
            case BuffType.GiantFruitGain: return new GiantFruitGainBuff();
            case BuffType.GlowingFruitGain: return new GlowingFruitGainBuff();
            case BuffType.HappyFlowerGain: return new HappyFlowerGainBuff();
            case BuffType.SuperiorFruitGain: return new SuperiorFruitGainBuff();
            case BuffType.SuperFlowerFertilizerGain: return new SuperFlowerFertilizerGainBuff();

            //遗物标记型 Buff（来源 = 遗物实例，无数值效果）
            case BuffType.ExplosiveSeed: return new ExplosiveSeedBuff();

            //流派蓝遗物：数值型（来源 = 遗物实例）
            case BuffType.MushroomRingGain: return new MushroomRingGainBuff();
            case BuffType.StrangeFruitGain: return new StrangeFruitGainBuff();

            //灾难诅咒（来源 = 灾难实例）
            case BuffType.DevaluationCurse: return new DevaluationCurseBuff();
            case BuffType.OvercrowdingCurse: return new OvercrowdingCurseBuff();
            case BuffType.WitherCurse: return new WitherCurseBuff();
            case BuffType.EnvyCurse: return new EnvyCurseBuff();
            case BuffType.InsectPlagueCurse: return new InsectPlagueCurseBuff();
            case BuffType.VirusCurse: return new VirusCurseBuff();

            //永恒增益（施加者死亡也不会被撤销）
            case BuffType.DeathGrassConsume: return new DeathGrassConsumeBuff();
            case BuffType.GinsengFruitGain: return new GinsengFruitGainBuff();
            case BuffType.SpiderLilyGain: return new SpiderLilyGainBuff();
            case BuffType.StepFlowerGain: return new StepFlowerGainBuff();
            case BuffType.TumbleweedGain: return new TumbleweedGainBuff();
            case BuffType.FlameFlowerConsume: return new FlameFlowerConsumeBuff();
            case BuffType.GoldenLotusGain: return new GoldenLotusGainBuff();

            default:
                if (type != BuffType.None)
                    Debug.LogWarning($"[BuffFactory] 未定义的 BuffType：{type}（记得在 Create 里补一个分支）");
                return null;
        }
    }

    /// <summary>某个类型是否是真实存在的 Buff</summary>
    public static bool IsDefined(BuffType type) => Create(type) != null;

    /// <summary>所有已定义的 BuffType（图鉴 / 调试遍历用），不含 <see cref="BuffType.None"/></summary>
    public static IEnumerable<BuffType> AllTypes
    {
        get
        {
            foreach (BuffType t in System.Enum.GetValues(typeof(BuffType)))
            {
                if (t != BuffType.None) yield return t;
            }
        }
    }
}
