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
    /// 本次浇水是否来自玩家手动浇水
    /// </summary>
    public bool isPlayerWater;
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
    /// 本次生长是否由玩家手动浇水触发
    /// </summary>
    public bool isPlayerWater;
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
/// 交租成功事件：<see cref="MainPlaying.OneDayEnd"/> 里成功扣掉租金之后发布一次<br/>
/// 只扣款成功才发（钱不够导致游戏失败时**不发**）
/// </summary>
public class RentPaidEventArgs : EventArgs
{
    /// <summary>本次实际交掉的租金</summary>
    public int amount;
}