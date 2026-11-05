using UnityEngine;

/// <summary>
/// 寒兰：兰类，蓝色品质，售价15，成长值5，金币值6<br/>
/// <b>场上任意「非寒兰」植物的滋养被移除时，自己获得相同层数的滋养</b><br/>
/// <br/>
/// 细节：<br/>
/// - 走 <see cref="BuffRemovedEventArgs"/>：只认「滋养」这一种 Buff，且持有者不能是寒兰（<b>自己也不会吃自己</b>，
///   两株寒兰之间也不会互相喂，否则会无限循环）。<br/>
/// - 滋养被移除的主要时机是<b>每天开始时兑现</b>（<see cref="NutrientBuff"/> 先整条撤掉再逐层浇水）。<br/>
/// - 拿到的滋养是「新的层」，同样留到下一个每天开始时兑现。
/// </summary>
public class ColdOrchidPlant : Plant
{
    public ColdOrchidPlant() : base(name: "寒兰", PlantType.ColdOrchid, growthTime: 5, coin: 6, price: 15, rarity: Rarity.Blue)
    {
        SpecialNames.Add(SpecialName.Orchid);
    }

    public override string Description =>
        $"成熟时获得{coin}金币。场上任意非寒兰植物的滋养被移除时，自身获得相同层数的滋养。";

    public override void Summon()
    {
        MainPlaying.Instance?.eventAggregator.Subscribe<BuffRemovedEventArgs>(OnBuffRemoved);
    }

    public override void Destroy()
    {
        //先解绑再 base.Destroy()：否则自己身上的滋养被清空时会收到自己的移除事件
        MainPlaying.Instance?.eventAggregator.Unsubscribe<BuffRemovedEventArgs>(OnBuffRemoved);

        base.Destroy();
    }

    private void OnBuffRemoved(BuffRemovedEventArgs e)
    {
        //自己可能在连锁里已经被铲掉了
        if (UI == null) return;

        Buff buff = e.buff;
        if (buff == null || buff.type != BuffType.Nutrient) return;

        Plant from = e.plant;
        if (from == null || from == this) return;

        //只吃「非寒兰」植物的滋养
        if (from.type == PlantType.ColdOrchid) return;

        int layers = buff.stack;
        if (layers <= 0) return;

        buffs.Add(BuffType.Nutrient, null, layers);
    }
}
