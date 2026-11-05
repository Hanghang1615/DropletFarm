/// <summary>
/// 内容筛选的<b>唯一入口</b>：商店刷植物 / 刷遗物时都过它<br/>
/// <br/>
/// 判定 = 「本局选中的流派」（<see cref="RunTribeSelection"/>）。<br/>
/// 因为可选流派本来就只能是已解锁的，所以这里不用再查 <see cref="PlayerProgress"/>。<br/>
/// <br/>
/// <b>无类型永远通过</b>（<see cref="Tribe.None"/>），保证玩家不管选哪几个流派，
/// 商店里始终有无流派植物 / 遗物兜底。
/// </summary>
public static class ContentFilter
{
    /// <summary>这个植物本局能不能出现在商店里</summary>
    public static bool Allows(PlantType type) => AllowsTribe(PlantTribeMap.Of(type));

    /// <summary>这个遗物本局能不能出现在商店里</summary>
    public static bool Allows(RelicType type) => AllowsTribe(RelicTribeMap.Of(type));

    /// <summary>某个流派本局是否被放行（<see cref="Tribe.None"/> 恒真）</summary>
    public static bool AllowsTribe(Tribe tribe) => RunTribeSelection.IsActive(tribe);
}
