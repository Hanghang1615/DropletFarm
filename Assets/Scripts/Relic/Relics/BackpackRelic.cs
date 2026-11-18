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
    public const int ExtraSlots = 2;

    /// <summary>
    /// 收租增加的比例
    /// </summary>
    private const float ExtraRentPercent = 15f;

    public BackpackRelic() : base(RelicType.Backpack, "背包", 50, Rarity.Golden, isUnique: true)
    {

    }

    public override string Description => $"额外获得{ExtraSlots}个遗物栏位，收租价格+{ExtraRentPercent:F0}%。";

    public override void Activate()
    {
        var mp = MainPlaying.Instance;

        //统一走 RelicShelf 的容量计算（难度基础 + 背包 + 商店升级），
        //不能直接写 DifficultyBaseRelicSlotCount + ExtraSlots，否则会把「额外遗物栏位」升级顶掉
        mp.Relics.RecomputeSlotCapacity();
        mp.rentMultiplier = 1f + ExtraRentPercent / 100f;

        mp.UpdateUIs();
    }

    public override void Deactivate()
    {
        var mp = MainPlaying.Instance;

        //⚠ SellRelic 是「先 Deactivate、后把背包从格子里摘掉」，
        //所以此刻 ComputeSlotCapacity() 还把背包的 +2 算在内，要手动减掉自己那份
        int capacity = Mathf.Max(
            MainPlaying.BaseRelicSlotCount,
            mp.Relics.ComputeSlotCapacity() - ExtraSlots);

        mp.SetRelicSlotCapacity(capacity);
        mp.rentMultiplier = 1f;

        mp.UpdateUIs();
    }
}
