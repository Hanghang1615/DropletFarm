using UnityEngine;

/// <summary>
/// 虎头兰：兰类，金色品质，售价40，成长值3，金币值1<br/>
/// <b>成熟时获得相当于自身娇贵层数的「虎头兰增益」</b>（每层获取金币数 +1），<b>不消耗娇贵</b><br/>
/// <br/>
/// 细节：<br/>
/// - 增益走 <see cref="BuffType.TigerOrchidGain"/>（<b>永恒增益</b>：加上就属于自己，来源死亡也不撤销），可无限叠加。<br/>
/// - 结算顺序：先按「当前的获取金币数」发钱，再叠增益 → 本次成熟只吃之前积累的部分。<br/>
/// - 自身的娇贵层数<b>不会</b>因为加增益而减少（只有娇贵自己的成长消耗会减）。
/// </summary>
public class TigerHeadOrchidPlant : Plant
{
    public TigerHeadOrchidPlant() : base(name: "虎头兰", PlantType.TigerHeadOrchid, growthTime: 3, coin: 1, price: 40, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币，金币值永久+自身当前娇贵层数。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }

        MatureCount++;
        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        //按当前娇贵层数叠增益（娇贵本身保持不动）
        int layers = buffs.GetStack(BuffType.Delicate);
        if (layers > 0) buffs.Add(BuffType.TigerOrchidGain, null, layers);

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance?.eventAggregator.Publish(ref e);
    }
}
