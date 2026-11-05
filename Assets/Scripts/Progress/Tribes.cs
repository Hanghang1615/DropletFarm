using System.Collections.Generic;

/// <summary>
/// 流派相关的静态工具：清单、显示名、<see cref="Tribe"/> ↔ <see cref="SpecialName"/> 互转<br/>
/// <br/>
/// <b>加新流派只改这里 + <see cref="Tribe"/> 枚举</b>：
/// 融合植物（被视为所有类型）和「我全都要」遗物都是遍历 <see cref="AllSpecialNames"/>，
/// 所以它们会自动跟上，不用手工补标签。
/// </summary>
public static class Tribes
{
    /// <summary>
    /// 全部<b>真实流派</b>，<b>顺序 = 解锁顺序</b>（<see cref="PlayerProgress"/> 按这个顺序放行）<br/>
    /// 不含 <see cref="Tribe.None"/>：无类型永远可用，不参与解锁
    /// </summary>
    private static readonly Tribe[] all =
    {
        Tribe.Grass,
        Tribe.Flower,
        Tribe.Mushroom,
        Tribe.Fruit,
        Tribe.Orchid,
    };

    /// <summary>全部真实流派（按解锁顺序）</summary>
    public static IReadOnlyList<Tribe> All => all;

    /// <summary>
    /// 全部流派对应的<b>植物标签</b><br/>
    /// 「融合植物」和「我全都要」靠它一次性拿全 —— 加流派时这里自动跟着变长
    /// </summary>
    private static readonly SpecialName[] allSpecialNames =
    {
        SpecialName.Mushroom,
        SpecialName.Flower,
        SpecialName.Grass,
        SpecialName.Fruit,
        SpecialName.Orchid,
    };

    /// <summary>全部流派对应的植物标签（顺序固定，方便调试）</summary>
    public static IReadOnlyList<SpecialName> AllSpecialNames => allSpecialNames;

    /// <summary>某个流派在 <see cref="All"/> 里的下标；不是真实流派返回 -1</summary>
    public static int IndexOf(Tribe tribe)
    {
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == tribe) return i;
        }
        return -1;
    }

    /// <summary>流派的显示名（界面 / 提示文字用）</summary>
    public static string DisplayName(Tribe tribe)
    {
        switch (tribe)
        {
            case Tribe.Grass: return "草类";
            case Tribe.Flower: return "花类";
            case Tribe.Mushroom: return "蘑菇类";
            case Tribe.Fruit: return "果类";
            case Tribe.Orchid: return "兰类";
            default: return "无类型";
        }
    }

    /// <summary>流派 → 植物标签（<see cref="Tribe.None"/> 没有对应标签，返回 false）</summary>
    public static bool TryToSpecialName(Tribe tribe, out SpecialName name)
    {
        switch (tribe)
        {
            case Tribe.Grass: name = SpecialName.Grass; return true;
            case Tribe.Flower: name = SpecialName.Flower; return true;
            case Tribe.Mushroom: name = SpecialName.Mushroom; return true;
            case Tribe.Fruit: name = SpecialName.Fruit; return true;
            case Tribe.Orchid: name = SpecialName.Orchid; return true;
            default: name = default; return false;
        }
    }
}
