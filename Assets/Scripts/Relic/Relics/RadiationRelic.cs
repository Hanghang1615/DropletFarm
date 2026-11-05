/// <summary>
/// 辐射：蓝色品质，价格30，唯一<br/>
/// <b>每天结束时，场上所有植物的滋养与娇贵层数互换</b><br/>
/// <br/>
/// 细节：<br/>
/// - 挂 <see cref="AfterOneDayEndEventArgs"/>：租金、灾难都结算完，进下一天前的最后一刻。<br/>
/// - 互换走 <see cref="BuffManager.SwapLayers"/>，全程静默：<b>不发添加/移除事件</b>，
///   所以寒兰不会因为「滋养被移除」白拿层数（那不是真的移除，只是换了个名字）。<br/>
/// - 一边为 0 时互换后就变成「只有另一种」；两边都是 0 的植物直接跳过。<br/>
/// - 互换后 source 被抹平为 null（滋养 / 娇贵本来就不按来源撤销，无影响）。<br/>
/// - 用快照遍历：互换本身不改场地，但保持与其它遗物一致的写法。
/// </summary>
public class RadiationRelic : Relic
{
    public RadiationRelic() : base(RelicType.Radiation, "辐射", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description => "每天结束时，所有植物的滋养与娇贵层数互换。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayEndEventArgs>(OnOneDayEnd);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayEndEventArgs>(OnOneDayEnd);
    }

    private void OnOneDayEnd(AfterOneDayEndEventArgs e)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.plants == null) return;

        //先快照：互换本身不改场地，但避免与其它「日结里改场地」的效果交错
        System.Collections.Generic.List<Plant> targets = new();

        for (int y = 0; y < mp.size; y++)
        {
            for (int x = 0; x < mp.size; x++)
            {
                Plant p = mp.plants[y][x];
                if (p == null || p.UI == null) continue;

                targets.Add(p);
            }
        }

        for (int i = 0; i < targets.Count; i++)
        {
            Plant p = targets[i];
            if (p == null || p.UI == null) continue;

            p.buffs.SwapLayers(BuffType.Nutrient, BuffType.Delicate);
        }
    }
}
