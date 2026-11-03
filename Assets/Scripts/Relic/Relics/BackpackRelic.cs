using UnityEngine;

/// <summary>
/// 背包：金色品质，价格50，唯一<br/>
/// 额外获得2个遗物栏位，收租价格增加20%
/// </summary>
public class BackpackRelic : Relic
{
    /// <summary>
    /// 额外增加的遗物栏位数
    /// </summary>
    private const int ExtraSlots = 2;

    /// <summary>
    /// 收租增加的比例
    /// </summary>
    private const float ExtraRentPercent = 20f;

    public BackpackRelic() : base(RelicType.Backpack, "背包", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"额外获得{ExtraSlots}个遗物栏位，收租价格增加{ExtraRentPercent:F0}%。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;

        mp.SetRelicSlotCapacity(MainPlaying.DifficultyBaseRelicSlotCount + ExtraSlots);
        mp.rentMultiplier = 1f + ExtraRentPercent / 100f;

        mp.UpdateUIs();
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;

        //正常流程下额外栏位里已经没有遗物（回收前会拦住），这里照常缩容
        mp.SetRelicSlotCapacity(MainPlaying.DifficultyBaseRelicSlotCount);
        mp.rentMultiplier = 1f;

        mp.UpdateUIs();
    }
}
