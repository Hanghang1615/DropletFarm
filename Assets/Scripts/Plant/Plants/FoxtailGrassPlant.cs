using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 狗尾草：草类，绿色品质，价格6，成长值2，金币值6<br/>
/// 每次成熟后自身获取金币数永久 -1；获取金币数降到 0 时立即枯死<br/>
/// <b>死亡时返还 4 滴水</b>（用户 2026-11-16 新增，任何死法都算）<br/>
/// 不只是自己扣，任何因素（臭臭花光环、贬值/萎靡灾难等）把获取金币数压到 0 也会死，
/// 统一靠 Plant.OnCoinChanged 这个钩子来判定，不依赖具体的扣钱路径
/// </summary>
public class FoxtailGrassPlant : Plant
{
    /// <summary>死亡时返还的水滴数</summary>
    private const int WaterGainOnDeath = 4;

    public FoxtailGrassPlant() : base(name: "狗尾草", PlantType.FoxtailGrass, growthTime: 2, coin: 6, price: 6, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时获得{coin}金币。每次成熟后自身金币值永久-1，降到0时死亡。死亡时返还{WaterGainOnDeath}滴水。";

    /// <summary>
    /// 死亡（除草剂铲除 / 灾难致死 / 被顶替 / 金币归零枯死）时返还 4 滴水<br/>
    /// <br/>
    /// ⚠ 放在 <see cref="Destroy"/> 而不是 <see cref="OnCoinChanged"/>：
    /// Destroy 是所有真正死亡的必经之路，能覆盖全部死法；
    /// 而免死（塑料植物）与叶子伞替死都在 Destroy **之前**就被拦下、不会走到这里，
    /// 正好符合「没真死就不该给水」。
    /// </summary>
    public override void Destroy()
    {
        var mp = MainPlaying.Instance;
        if (mp != null)
        {
            mp.waterCount += WaterGainOnDeath;

            //此时 UI 还没被 base.Destroy() 置空，可以飘水数字
            UI?.SummonWaterNumber(WaterGainOnDeath);
        }

        base.Destroy();
    }

    /// <summary>
    /// 是否正在执行「金币归零 → 枯死」的流程，防止 RemovePlant 过程里的金币变动再次触发
    /// </summary>
    private bool isDyingBecauseOfNoCoin;

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        //base 会：MatureCount++、按当前 coin 发钱、清空水与临时加成、发布成熟事件
        base.Maturing();

        //成熟事件里的订阅者可能已经把狗尾草弄没了
        if (UI == null) return;

        //自己的效果：获取金币数永久 -1（保底 0；扣到 0 时 OnCoinChanged 会让它枯死）
        ReduceCoin(1);

        //扣完刷新格子上的金币数字（归零枯死时 UI 已经是 null，这里用 ?. 兜住）
        UI?.UpdateInfos();
    }

    /// <summary>
    /// 获取金币数变化后检查是否归零：归零就直接枯死<br/>
    /// 注意：构造函数里就会调用一次，此时 UI 还是 null，必须直接返回
    /// </summary>
    protected override void OnCoinChanged()
    {
        if (isDyingBecauseOfNoCoin) return;

        //还没种到场上，或已经死了
        if (UI == null) return;

        if (coin > 0) return;

        isDyingBecauseOfNoCoin = true;
        try
        {
            //⚠ 死亡可能被挡下（叶子伞替死 / 塑料植物免死）。
            //那种情况下植物会留在场上，但金币已经是 0 —— 会变成「活着但永远发 0 金币」的僵尸，
            //而且还占着格子。这里回补金币，让它继续产出、也避免出现 0 金币的怪状态。
            if (!MainPlaying.Instance.RemovePlant(this))
            {
                //⚠ 必须按**最终值**补，不能固定加 1 点基础值：
                //身上还挂着负面金币 Buff（贬值 / 枯萎 / 臭臭花光环）时，
                //baseValue=1 算出来的 Value 依旧会被压成 0，还是僵尸。
                int deficit = 1 - coin.Value();
                if (deficit > 0) coin.baseValue += deficit;

                UI?.UpdateInfos();
            }

            //真死时的 4 滴水由 Destroy() 统一发放（覆盖所有死法，这里不重复给）
        }
        finally
        {
            isDyingBecauseOfNoCoin = false;
        }
    }
}
