using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 塑料植物：白色品质，无流派，售价1，成长值10，金币值0<br/>
/// 免除第一次死亡（被铲除 / 被杀 / 被顶替都算）；用掉之后描述里不再显示这条<br/>
/// <br/>
/// ⚠️ 拦截点在 <see cref="MainPlaying.RemovePlant"/> / <see cref="MainPlaying.ChangePlant"/> 里，
/// 通过 <see cref="Plant.TryPreventDeath"/> 询问。**绝不能**改在 Destroy() 里：
/// 那两个方法都是「先 Destroy（置空 UI + 发死亡事件），再改网格/销毁预制体」，
/// 在 Destroy 里跳过会让植物变成 UI 已空却还在网格里的僵尸对象。
/// </summary>
public class PlasticPlant : Plant
{
    /// <summary>
    /// 免死是否已经用掉
    /// </summary>
    private bool deathPrevented;

    public PlasticPlant() : base(name: "塑料植物", PlantType.PlasticPlant, growthTime: 10, coin: 0, price: 1, rarity: Rarity.White)
    {
        //无流派：不加任何 SpecialName
    }

    /// <summary>
    /// 用掉免死之后，这条描述就不再显示（换成一句状态说明，避免 Tooltip 里出现空描述）
    /// </summary>
    public override string Description =>
        deathPrevented ? "免死能力已用尽。" : "种下后，免除第一次死亡。";

    /// <summary>
    /// 免死：只在真正「被移除」时生效（RemovePlant / ChangePlant 会先问这里）<br/>
    /// 返回 true 表示这一次移除被取消、植物仍留在场上，调用方必须立刻停止后续销毁流程
    /// </summary>
    public override bool TryPreventDeath()
    {
        //已经用掉了：第二次必须真的死
        if (deathPrevented) return false;

        //自己已经被销毁（例如同一批连锁里先被真移除过），不再处理
        if (UI == null) return false;

        deathPrevented = true;

        //描述文本会跟着变，这里刷一下格子；Tooltip 是实时读 Description 的，移开鼠标再回来就会更新
        UI.UpdateInfos();

        return true;
    }
}
