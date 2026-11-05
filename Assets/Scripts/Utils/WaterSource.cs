/// <summary>
/// 一次「生长」的<b>水来源</b><br/>
/// <br/>
/// 取代原来那个裸 <c>bool isPlayerWater</c>：光是「是不是玩家浇的」已经不够用了，
/// 各种遗物 / Buff 需要按来源区分（例如「蘑菇浇水」才生效的效果）。<br/>
/// <br/>
/// <b>用结构体是为了以后还能加属性</b>：新来源加一个 bool 字段 + 一个工厂方法即可，
/// 调用点不用整片改签名。<br/>
/// <br/>
/// <b>三个来源可以同时成立</b>（例如以后出现「蘑菇玩家浇水」），判断时按需读对应字段，
/// 不要写成互斥的 else-if。
/// </summary>
public struct WaterSource
{
    /// <summary>玩家手动浇水（点格子 / Ctrl 长按）</summary>
    public bool isPlayerWater;

    /// <summary>由蘑菇类植物的效果造成的生长</summary>
    public bool isMushroomWater;

    /// <summary>
    /// 滋养类浇水（降级 / 加速成长等「额外buff」型来源）<br/>
    /// <b>目前还没有任何地方会用</b>，预留给以后的植物类型
    /// </summary>
    public bool isNutrientWater;

    /// <summary>什么来源都没有（纯系统 / 灾难逼迫）</summary>
    public static WaterSource None => default;

    /// <summary>玩家手动浇水</summary>
    public static WaterSource Player => new WaterSource { isPlayerWater = true };

    /// <summary>蘑菇类植物造成的生长</summary>
    public static WaterSource Mushroom => new WaterSource { isMushroomWater = true };

    /// <summary>滋养类浇水（预留）</summary>
    public static WaterSource Nutrient => new WaterSource { isNutrientWater = true };
}
