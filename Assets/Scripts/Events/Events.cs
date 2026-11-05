using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 一天开始前事件
/// </summary>
public class BeforeOneDayStartEventArgs : EventArgs
{
    public static readonly BeforeOneDayStartEventArgs Shared = new();
}

/// <summary>
/// 一天开始后事件
/// </summary>
public class AfterOneDayStartEventArgs : EventArgs
{
    public static readonly AfterOneDayStartEventArgs Shared = new();
}

/// <summary>
/// 一天结束前事件
/// </summary>
public class BeforeOneDayEndEventArgs : EventArgs
{
    public static readonly BeforeOneDayEndEventArgs Shared = new();
}

/// <summary>
/// 一天结束后事件
/// </summary>
public class AfterOneDayEndEventArgs : EventArgs
{
    public static readonly AfterOneDayEndEventArgs Shared = new();
}

/// <summary>
/// 植物被水浇事件<br/>
/// 在植物真的生长（water+1）**之前**发布，订阅者把 CanWater 置 false 即可否决这次生长<br/>
/// 例：遗物「汇流」会把它改成「不生长，改为获得1滴水」
/// </summary>
public class PlantWateredEventArgs : EventArgs
{
    public Plant plant;
    /// <summary>
    /// 本次生长的水来源（玩家 / 蘑菇 / 滋养，可多个同时成立）
    /// </summary>
    public WaterSource water;
    /// <summary>
    /// 是否允许这次生长，订阅者置 false 表示否决
    /// </summary>
    public bool CanWater = true;
}

/// <summary>
/// 玩家浇水事件
/// </summary>
public class PlayerWaterEventArgs : EventArgs
{
    public static readonly PlayerWaterEventArgs shared = new();
}

/// <summary>
/// 玩家浇水完成事件：玩家手动给某一株植物浇完水、且由此引发的连锁生长全部结算完后发布<br/>
/// 遗物可以订阅它来给被浇水的植物追加效果（加植物需要能继续触发连锁时用 MainPlaying.PlayerWaterPlant）
/// </summary>
public class PlayerWateredPlantEventArgs : EventArgs
{
    public Plant plant;
}

/// <summary>
/// 植物生长事件：植物成功生长1次（水+1）后发布，成熟的那一次也算一次生长
/// </summary>
public class PlantGrewEventArgs : EventArgs
{
    public Plant plant;
    /// <summary>
    /// 本次生长的水来源（玩家 / 蘑菇 / 滋养，可多个同时成立）
    /// </summary>
    public WaterSource water;
}

/// <summary>
/// 植物成熟事件
/// </summary>
public class PlantMaturingEventArgs : EventArgs
{
    public Plant plant;
}

/// <summary>
/// 植物死亡事件
/// </summary>
public class PlantDeathEventArgs : EventArgs
{
    public Plant plant;
}

/// <summary>
/// 植物位置变化事件：批量移动/交换完成后发布一次（如季风、风滚草）<br/>
/// 「影响周围植物」的光环类植物要订阅它重算影响范围
/// </summary>
public class PlantMovedEventArgs : EventArgs
{
    public List<Plant> plants;
}

/// <summary>
/// 植物种下事件（新种下/原地替换都会触发）<br/>
/// 遗物可以订阅它来修改玩家后来买到的植物
/// </summary>
public class PlantPlantedEventArgs : EventArgs
{
    public Plant plant;
}

/// <summary>
/// 植物的<b>流派标签</b>（<see cref="Plant.SpecialNames"/>）被改过了<br/>
/// <br/>
/// 发布方：「我全都要」「花之痴迷」这类改标签的遗物（挂上或撤下标签后各发一次）。<br/>
/// <br/>
/// <b>为什么要这个事件</b>：标签是植物的身份，很多持续型效果（黄金草看草、金针菇看蘑菇、
/// 发光果/巨大果实看果、超级花肥看花…）都靠它求值。这些效果只订阅了
/// 种下/死亡/移动，标签一变它们不会重算 —— 买了「我全都要」以后，
/// 中间四格原来不是草类的植物就吃不到黄金草加成。<br/>
/// <br/>
/// ⚠ 只发给<b>持续型</b>效果。「草出现那一刻掷 80%」这类一次性效果<b>不要</b>订阅它：
/// 补发标签不等于「又出现了一株草」。
/// </summary>
public class PlantSpecialNameChangedEventArgs : EventArgs
{
    /// <summary>本次标签被改过的植物</summary>
    public List<Plant> plants;
}

/// <summary>
/// 交租成功事件：<see cref="MainPlaying.OneDayEnd"/> 里成功扣掉租金之后发布一次<br/>
/// 只扣款成功才发（钱不够导致游戏失败时**不发**）
/// </summary>
public class RentPaidEventArgs : EventArgs
{
    /// <summary>本次实际交掉的租金</summary>
    public int amount;
}

/// <summary>
/// Buff 被添加事件<br/>
/// <br/>
/// <b>可以否决</b>：订阅者把 <see cref="success"/> 置 false，本次添加就会整体回滚
/// （什么都不改、也不会有 Buff 进表）。这是给「某些条件下禁止挂某类 Buff」预留的接口，
/// 现在没有订阅者会否决它。<br/>
/// <br/>
/// ⚠ <b>每次都要 new</b>，不能用 <c>static readonly Shared</c> 单例——这个事件带可变状态，
/// 复用实例会让上一次的 success=false 串到下一次。
/// </summary>
public class BuffAddedEventArgs : EventArgs
{
    /// <summary>被添加的 Buff（否决场景里也是一个临时实例，用完即弃）</summary>
    public Buff buff;
    /// <summary>Buff 的持有者</summary>
    public Plant plant;
    /// <summary>Buff 的施加者（遗物 / 灾难 / 植物），null 表示系统</summary>
    public object source;
    /// <summary>是否添加成功 / 是否允许添加，订阅者置 false 可否决</summary>
    public bool success = true;
}

/// <summary>
/// Buff 被移除事件（只用于通知）<br/>
/// <br/>
/// <b>刻意不带 success 标记</b>：如果可以否决移除，就会出现「玩家卖了遗物但效果还在」
/// 这类极难排查的 bug，所以移除一律强制生效、只对外广播结果。
/// </summary>
public class BuffRemovedEventArgs : EventArgs
{
    /// <summary>被移除的 Buff</summary>
    public Buff buff;
    /// <summary>Buff 的持有者</summary>
    public Plant plant;
    /// <summary>Buff 的施加者（遗物 / 灾难 / 植物），null 表示系统</summary>
    public object source;
}
